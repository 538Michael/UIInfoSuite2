using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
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
    (Texture2D texture, Rectangle sourceRect) = GetIcon(order);
    QuestPingBox.Show(_helper, texture, sourceRect, objective.GetCount(), objective.GetMaxCount());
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
