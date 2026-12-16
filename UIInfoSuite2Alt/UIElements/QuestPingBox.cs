using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using UIInfoSuite2Alt.Infrastructure;

namespace UIInfoSuite2Alt.UIElements;

/// <summary>Fills vanilla's "x/y" quest ping box under the clock, which the game only does for Help Wanted quests.</summary>
internal static class QuestPingBox
{
  private const int PingDurationMs = 3000;

  // Width in px of the vanilla frame's text area, used to decide how far to stretch it
  private const int TextRoomPx = 72;

  // Set when a game update renames the private fields, so we log once instead of every ping
  private static bool _broken;

  private static IModHelper? _helper;

  // Ping taken over from vanilla so it can be drawn below our icon row instead of on top of it
  private static Texture2D? _texture;
  private static Rectangle _sourceRect;
  private static string? _text;
  private static int _remainingMs;

  public static void Init(IModHelper helper)
  {
    _helper = helper;
    helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
  }

  /// <summary>Moves any vanilla ping (Help Wanted or ours) out of the game's draw so <see cref="Draw"/> can place it.</summary>
  private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
  {
    DayTimeMoneyBox? box = Game1.dayTimeMoneyBox;
    if (_broken || AndroidHud.IsAndroid || _helper == null || box == null || !Context.IsWorldReady)
    {
      return;
    }

    try
    {
      if (_remainingMs > 0)
      {
        _remainingMs -= (int)Game1.currentGameTime.ElapsedGameTime.TotalMilliseconds;
      }

      IReflectedField<int> timer = _helper.Reflection.GetField<int>(box, "questNotificationTimer");
      if (timer.GetValue() <= 0)
      {
        return;
      }

      _remainingMs = timer.GetValue();
      _texture = _helper.Reflection.GetField<Texture2D>(box, "questPingTexture").GetValue();
      _sourceRect = _helper.Reflection.GetField<Rectangle>(box, "questPingSourceRect").GetValue();
      _text = _helper.Reflection.GetField<string?>(box, "questPingString").GetValue();
      timer.SetValue(0);
    }
    catch (Exception ex)
    {
      _broken = true;
      _remainingMs = 0;
      ModEntry.MonitorObject.Log(
        $"QuestPingBox: could not move quest ping, leaving it to the game ({ex.Message})",
        LogLevel.Warn
      );
    }
  }

  /// <summary>Same look as vanilla's ping box, but never above the bottom of our icon row.</summary>
  public static void Draw(SpriteBatch b)
  {
    DayTimeMoneyBox? box = Game1.dayTimeMoneyBox;
    if (
      _remainingMs <= 0
      || _texture == null
      || box == null
      || !UIElementUtils.IsRenderingNormally()
    )
    {
      return;
    }

    Vector2 pos = box.position + new Vector2(27f, 76f) * 4f;
    pos.Y = Math.Max(pos.Y, IconHandler.Handler.IconsBottomY + 8);

    // Vanilla's frame only fits short counts ("3/5"); stretch the tab for longer ones ("100/150")
    float textWidth = _text == null ? 0f : Game1.smallFont.MeasureString(_text).X;
    int extra = (int)Math.Ceiling(Math.Max(0f, textWidth - TextRoomPx) / 4f) * 4;

    // The frame is 39 source px wide: left 28 | stretchable column 28 | right 11 (shares col 28)
    b.Draw(
      Game1.mouseCursors_1_6,
      pos,
      new Rectangle(257, 228, 28, 18),
      Color.White,
      0f,
      Vector2.Zero,
      4f,
      SpriteEffects.None,
      0.9f
    );
    if (extra > 0)
    {
      b.Draw(
        Game1.mouseCursors_1_6,
        new Rectangle((int)pos.X + 28 * 4, (int)pos.Y, extra, 18 * 4),
        new Rectangle(257 + 28, 228, 1, 18),
        Color.White,
        0f,
        Vector2.Zero,
        SpriteEffects.None,
        0.9f
      );
    }
    b.Draw(
      Game1.mouseCursors_1_6,
      pos + new Vector2(28 * 4 + extra, 0f),
      new Rectangle(257 + 28, 228, 11, 18),
      Color.White,
      0f,
      Vector2.Zero,
      4f,
      SpriteEffects.None,
      0.9f
    );
    b.Draw(
      _texture,
      pos + new Vector2(4f, 4f),
      _sourceRect,
      Color.White,
      0f,
      Vector2.Zero,
      4f,
      SpriteEffects.None,
      0.91f
    );
    if (_text != null)
    {
      Utility.drawTextWithShadow(
        b,
        _text,
        Game1.smallFont,
        pos
          + new Vector2(27f * 4f + extra / 2f, 9.5f * 4f)
          - Game1.smallFont.MeasureString(_text) * 0.5f,
        Game1.textColor
      );
    }
    else
    {
      b.Draw(
        Game1.mouseCursors_1_6,
        pos + new Vector2(22f, 5f) * 4f,
        new Rectangle(297, 229, 9, 8),
        Color.White,
        0f,
        Vector2.Zero,
        4f,
        SpriteEffects.None,
        0.91f
      );
    }
  }

  /// <param name="count">Current progress. Text is omitted once it reaches <paramref name="max"/>, as in vanilla.</param>
  public static void Show(
    IModHelper helper,
    Texture2D texture,
    Rectangle sourceRect,
    int count,
    int max
  )
  {
    DayTimeMoneyBox? box = Game1.dayTimeMoneyBox;
    if (_broken || box == null)
    {
      return;
    }

    try
    {
      helper.Reflection.GetField<Texture2D>(box, "questPingTexture").SetValue(texture);
      helper.Reflection.GetField<Rectangle>(box, "questPingSourceRect").SetValue(sourceRect);
      helper
        .Reflection.GetField<string?>(box, "questPingString")
        .SetValue(count < max ? $"{count}/{max}" : null);
      helper.Reflection.GetField<int>(box, "questNotificationTimer").SetValue(PingDurationMs);
    }
    catch (Exception ex)
    {
      _broken = true;
      ModEntry.MonitorObject.Log(
        $"QuestPingBox: could not set quest ping, disabling progress pings ({ex.Message})",
        LogLevel.Warn
      );
    }
  }
}
