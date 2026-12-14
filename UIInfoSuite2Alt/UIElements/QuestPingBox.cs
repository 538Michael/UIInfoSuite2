using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace UIInfoSuite2Alt.UIElements;

/// <summary>Fills vanilla's "x/y" quest ping box under the clock, which the game only does for Help Wanted quests.</summary>
internal static class QuestPingBox
{
  private const int PingDurationMs = 3000;

  // Set when a game update renames the private fields, so we log once instead of every ping
  private static bool _broken;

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
