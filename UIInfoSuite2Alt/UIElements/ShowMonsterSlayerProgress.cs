using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData;

namespace UIInfoSuite2Alt.UIElements;

/// <summary>
/// Pings the clock-side "x/y" box for Adventurer's Guild monster slayer goals, which vanilla never does.
/// The icon is the sprite of the monster just killed.
/// </summary>
internal class ShowMonsterSlayerProgress : IDisposable
{
  private readonly IModHelper _helper;
  private readonly Dictionary<string, int> _lastKills = new();

  // Vanilla draws the ping icon at 4x in a 16x16 slot (16x16 px source), so bigger frames are shrunk to fit.
  private const int SlotSize = 16;

  // Cached per monster, including failures (null) so a missing sprite is only logged once
  private readonly Dictionary<string, (Texture2D texture, Rectangle sourceRect)?> _icons = new();

  public ShowMonsterSlayerProgress(IModHelper helper)
  {
    _helper = helper;
  }

  public void Dispose()
  {
    ToggleOption(false);
  }

  public void ToggleOption(bool show)
  {
    _helper.Events.GameLoop.UpdateTicked -= OnUpdateTicked;
    _helper.Events.GameLoop.DayStarted -= OnResetState;
    _helper.Events.GameLoop.ReturnedToTitle -= OnResetState;
    _lastKills.Clear();

    if (show)
    {
      _helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
      _helper.Events.GameLoop.DayStarted += OnResetState;
      _helper.Events.GameLoop.ReturnedToTitle += OnResetState;
    }
  }

  private void OnResetState(object? sender, EventArgs e)
  {
    _lastKills.Clear();
  }

  private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
  {
    // Kills only change on game ticks, so a few times a second is plenty
    if (!Context.IsWorldReady || !e.IsMultipleOf(6))
    {
      return;
    }

    Dictionary<string, MonsterSlayerQuestData> goals = DataLoader.MonsterSlayerQuests(
      Game1.content
    );

    // Find which monsters were killed since the last check (first sighting only sets a baseline)
    var killedNow = new Dictionary<string, int>();
    foreach (string target in goals.Values.Where(g => g.Targets != null).SelectMany(g => g.Targets))
    {
      int kills = Game1.stats.getMonstersKilled(target);
      bool seen = _lastKills.TryGetValue(target, out int previous);
      _lastKills[target] = kills;
      if (seen && kills > previous)
      {
        killedNow[target] = kills - previous;
      }
    }

    foreach ((string monster, int delta) in killedNow)
    {
      Ping(goals.Values, monster, delta);
    }
  }

  private void Ping(IEnumerable<MonsterSlayerQuestData> goals, string monster, int delta)
  {
    // Of the unfinished goals this monster counts toward, show the closest to done
    MonsterSlayerQuestData? best = null;
    int bestTotal = 0;
    foreach (MonsterSlayerQuestData goal in goals)
    {
      if (goal.Targets == null || !goal.Targets.Contains(monster))
      {
        continue;
      }

      int total = goal.Targets.Sum(Game1.stats.getMonstersKilled);
      // Already finished before this kill: nothing left to track
      if (total - delta >= goal.Count)
      {
        continue;
      }

      if (best == null || goal.Count - total < best.Count - bestTotal)
      {
        best = goal;
        bestTotal = total;
      }
    }

    if (best == null)
    {
      return;
    }

    (Texture2D texture, Rectangle sourceRect)? icon = GetMonsterIcon(monster);
    if (icon is { } sprite)
    {
      QuestPingBox.Show(_helper, sprite.texture, sprite.sourceRect, bestTotal, best.Count);
    }
  }

  private (Texture2D texture, Rectangle sourceRect)? GetMonsterIcon(string monster)
  {
    if (!_icons.TryGetValue(monster, out (Texture2D texture, Rectangle sourceRect)? icon))
    {
      icon = BuildMonsterIcon(monster);
      _icons[monster] = icon;
    }

    return icon;
  }

  private (Texture2D texture, Rectangle sourceRect)? BuildMonsterIcon(string monster)
  {
    string asset = $"Characters\\Monsters\\{monster}";
    // Frost Jelly and Sludge are recolored Green Slimes with no sheet of their own
    if (!Game1.content.DoesAssetExist<Texture2D>(asset))
    {
      asset = "Characters\\Monsters\\Green Slime";
    }

    try
    {
      Texture2D sheet = Game1.content.Load<Texture2D>(asset);
      Rectangle frame = Rectangle.Intersect(GetFrame(monster), sheet.Bounds);
      if (frame.Width <= SlotSize && frame.Height <= SlotSize)
      {
        return (sheet, frame);
      }

      return (ShrinkToSlot(sheet, frame), new Rectangle(0, 0, SlotSize, SlotSize));
    }
    catch (Exception ex)
    {
      ModEntry.MonitorObject.Log(
        $"ShowMonsterSlayerProgress: no sprite for '{monster}', skipping its pings ({ex.Message})",
        LogLevel.Trace
      );
      return null;
    }
  }

  /// <summary>
  /// Copies <paramref name="frame"/> into a new 16x16 texture, scaled down (aspect kept, centered) by averaging.
  /// Done on the CPU so it's safe outside the draw loop; the result is cached per monster.
  /// </summary>
  private static Texture2D ShrinkToSlot(Texture2D sheet, Rectangle frame)
  {
    var source = new Color[frame.Width * frame.Height];
    sheet.GetData(0, frame, source, 0, source.Length);

    float scale = Math.Min(SlotSize / (float)frame.Width, SlotSize / (float)frame.Height);
    int outWidth = Math.Max(1, (int)Math.Round(frame.Width * scale));
    int outHeight = Math.Max(1, (int)Math.Round(frame.Height * scale));
    int offsetX = (SlotSize - outWidth) / 2;
    int offsetY = (SlotSize - outHeight) / 2;

    var pixels = new Color[SlotSize * SlotSize];
    for (int oy = 0; oy < outHeight; oy++)
    {
      for (int ox = 0; ox < outWidth; ox++)
      {
        int x0 = (int)(ox / scale);
        int x1 = Math.Min(frame.Width, Math.Max(x0 + 1, (int)Math.Ceiling((ox + 1) / scale)));
        int y0 = (int)(oy / scale);
        int y1 = Math.Min(frame.Height, Math.Max(y0 + 1, (int)Math.Ceiling((oy + 1) / scale)));

        // Content textures are premultiplied, so averaging the channels directly is correct
        int r = 0,
          g = 0,
          b = 0,
          a = 0,
          n = 0;
        for (int y = y0; y < y1; y++)
        {
          for (int x = x0; x < x1; x++)
          {
            Color c = source[y * frame.Width + x];
            r += c.R;
            g += c.G;
            b += c.B;
            a += c.A;
            n++;
          }
        }

        pixels[(offsetY + oy) * SlotSize + offsetX + ox] = new Color(r / n, g / n, b / n, a / n);
      }
    }

    var result = new Texture2D(Game1.graphics.GraphicsDevice, SlotSize, SlotSize);
    result.SetData(pixels);
    return result;
  }

  /// <summary>
  /// First idle frame of each monster's sheet, so the whole sprite shows. Frame sizes follow the table in
  /// PerfectionHandbook (Mushymato), which in turn is based on StardewUI's MonsterViewModel (focustense, MIT).
  /// </summary>
  private static Rectangle GetFrame(string monster)
  {
    return monster switch
    {
      // Tinted slimes live on the Green Slime sheet as 16x16 variants (same crops vanilla's quest ping uses)
      "Frost Jelly" => new Rectangle(16, 264, 16, 16),
      "Sludge" => new Rectangle(32, 264, 16, 16),
      "Bat"
      or "Frost Bat"
      or "Lava Bat"
      or "Iridium Bat"
      or "Ghost"
      or "Carbon Ghost"
      or "Putrid Ghost"
      or "Fly"
      or "Grub"
      or "Stone Golem"
      or "Wilderness Golem"
      or "Iridium Golem"
      or "False Magma Cap"
      or "Dust Spirit"
      or "Shadow Shaman" => new Rectangle(0, 0, 16, 24),
      "Duggy" or "Magma Duggy" => new Rectangle(0, 24, 16, 24),
      "Rock Crab" or "Lava Crab" or "Iridium Crab" or "Truffle Crab" => new Rectangle(
        16,
        0,
        16,
        24
      ),
      "Blue Squid" => new Rectangle(0, 0, 24, 24),
      "Green Slime"
      or "Tiger Slime"
      or "Skeleton"
      or "Skeleton Mage"
      or "Mummy"
      or "Shadow Brute"
      or "Shadow Guy" => new Rectangle(0, 0, 16, 32),
      "Shadow Sniper" or "Big Slime" or "Pepper Rex" or "Spider" or "Serpent" or "Royal Serpent" =>
        new Rectangle(0, 0, 32, 32),
      "Crow" => new Rectangle(0, 0, 64, 64),
      _ => new Rectangle(0, 0, 16, 16),
    };
  }
}
