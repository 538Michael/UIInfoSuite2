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
  private readonly HashSet<string> _missingSprites = new();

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
    // Frost Jelly and Sludge are recolored Green Slimes drawn from the Green Slime sheet
    string asset = monster is "Frost Jelly" or "Sludge" ? "Green Slime" : monster;
    try
    {
      Texture2D texture = Game1.content.Load<Texture2D>($"Characters\\Monsters\\{asset}");
      return (texture, GetSourceRect(monster));
    }
    catch (Exception ex)
    {
      if (_missingSprites.Add(monster))
      {
        ModEntry.MonitorObject.Log(
          $"ShowMonsterSlayerProgress: no sprite for '{monster}', skipping its pings ({ex.Message})",
          LogLevel.Trace
        );
      }

      return null;
    }
  }

  /// <summary>Same per-monster crops vanilla uses for the Help Wanted slay quest ping (DayTimeMoneyBox.pingQuest).</summary>
  private static Rectangle GetSourceRect(string monster)
  {
    if (monster == "Green Slime")
    {
      return new Rectangle(0, 264, 16, 16);
    }

    if (monster.Contains("Frost"))
    {
      return new Rectangle(16, 264, 16, 16);
    }

    if (monster.Contains("Sludge"))
    {
      return new Rectangle(32, 264, 16, 16);
    }

    if (monster == "Dust Spirit")
    {
      return new Rectangle(0, 9, 16, 16);
    }

    if (monster.Contains("Crab"))
    {
      return new Rectangle(48, 106, 16, 16);
    }

    if (monster.Contains("Duggy"))
    {
      return new Rectangle(0, 32, 16, 16);
    }

    if (monster == "Squid Kid")
    {
      return new Rectangle(0, 0, 16, 16);
    }

    return new Rectangle(0, 5, 16, 16);
  }
}
