using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Menus;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using UIInfoSuite2Alt.Infrastructure.Extensions;

namespace UIInfoSuite2Alt.UIElements;

/// <summary>
/// Vanilla shows the "x/y" quest ping under the clock for Help Wanted quests only. This reuses that same
/// box for special-order progress (Willy's fish orders, Qi's gift orders, ...).
/// </summary>
internal class ShowSpecialOrderProgress : IDisposable
{
  private const int PingDurationMs = 3000;

  private readonly IModHelper _helper;
  private readonly Dictionary<OrderObjective, int> _lastCounts = new();

  public ShowSpecialOrderProgress(IModHelper helper)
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
    _lastCounts.Clear();

    if (show)
    {
      _helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
      _helper.Events.GameLoop.DayStarted += OnResetState;
      _helper.Events.GameLoop.ReturnedToTitle += OnResetState;
    }
  }

  private void OnResetState(object? sender, EventArgs e)
  {
    _lastCounts.Clear();
  }

  private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
  {
    // Counts only change on game ticks, so a few times a second is plenty
    if (!Context.IsWorldReady || !e.IsMultipleOf(6))
    {
      return;
    }

    foreach (SpecialOrder order in Game1.player.team.specialOrders)
    {
      foreach (OrderObjective objective in order.objectives)
      {
        int count = objective.GetCount();
        // First sighting only records a baseline, so loading a save or a new order doesn't ping
        bool seen = _lastCounts.TryGetValue(objective, out int previous);
        _lastCounts[objective] = count;

        if (seen && count > previous && objective.ShouldShowProgress())
        {
          Ping(order, objective);
        }
      }
    }
  }

  private void Ping(SpecialOrder order, OrderObjective objective)
  {
    DayTimeMoneyBox? box = Game1.dayTimeMoneyBox;
    if (box == null)
    {
      return;
    }

    try
    {
      (Texture2D texture, Rectangle sourceRect) = GetIcon(order);
      int max = objective.GetMaxCount();
      int count = objective.GetCount();

      _helper.Reflection.GetField<Texture2D>(box, "questPingTexture").SetValue(texture);
      _helper.Reflection.GetField<Rectangle>(box, "questPingSourceRect").SetValue(sourceRect);
      // Vanilla leaves the text off once the quest is complete
      _helper
        .Reflection.GetField<string?>(box, "questPingString")
        .SetValue(count < max ? $"{count}/{max}" : null);
      _helper.Reflection.GetField<int>(box, "questNotificationTimer").SetValue(PingDurationMs);
    }
    catch (Exception ex)
    {
      // Private vanilla fields; a game update could rename them. Stop instead of logging every ping.
      ModEntry.MonitorObject.Log(
        $"ShowSpecialOrderProgress: could not set quest ping, disabling ({ex.Message})",
        LogLevel.Warn
      );
      ToggleOption(false);
    }
  }

  private static (Texture2D texture, Rectangle sourceRect) GetIcon(SpecialOrder order)
  {
    NPC? requester = Game1.getCharacterFromName(order.requester.Value);
    if (requester?.Sprite?.Texture != null)
    {
      return (requester.Sprite.Texture, requester.GetHeadShot());
    }

    // Requester missing (e.g. Qi isn't loaded as an NPC): fall back to a Qi Gem
    ParsedItemData gem = ItemRegistry.GetDataOrErrorItem("(O)858");
    return (gem.GetTexture(), gem.GetSourceRect());
  }
}
