using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;
using UIInfoSuite2Alt.Infrastructure;

namespace UIInfoSuite2Alt.UIElements;

/// <summary>Shows a HUD icon while Mr. Raccoon is ready to give a new request.</summary>
internal class ShowRaccoonRequestIcon : IDisposable
{
  private const int CooldownDays = 7;

  private readonly IModHelper _helper;
  private Texture2D? _icon;
  private readonly PerScreen<ClickableTextureComponent> _component = new(() =>
    new ClickableTextureComponent(
      new Rectangle(0, 0, 40, 37),
      null,
      new Rectangle(4, 4, 52, 48),
      40f / 52f
    )
  );

  public ShowRaccoonRequestIcon(IModHelper helper)
  {
    _helper = helper;
  }

  public void Dispose()
  {
    ToggleOption(false);
  }

  public void ToggleOption(bool show)
  {
    _helper.Events.Display.RenderingHud -= OnRenderingHud;

    if (show)
    {
      _helper.Events.Display.RenderingHud += OnRenderingHud;
    }
  }

  /// <summary>Same conditions as talking to him in the Forest: moved in, none in progress, cooldown over.</summary>
  public static bool IsNewRequestAvailable()
  {
    if (
      !Context.IsWorldReady
      || !Game1.MasterPlayer.mailReceived.Contains("raccoonMovedIn")
      || Game1.netWorldState.Value.SeasonOfCurrentRacconBundle != -1
    )
    {
      return false;
    }

    var world = Game1.netWorldState.Value;
    return world.TimesFedRaccoons == 0
      || world.Date.TotalDays - world.DaysPlayedWhenLastRaccoonBundleWasFinished >= CooldownDays;
  }

  private void OnRenderingHud(object? sender, RenderingHudEventArgs e)
  {
    if (!UIElementUtils.IsRenderingNormally() || !IsNewRequestAvailable())
    {
      return;
    }

    _icon ??= AssetHelper.TryLoadTexture(_helper, "assets/raccoonIcon.png");
    if (_icon == null)
    {
      return;
    }

    IconHandler.Handler.EnqueueIcon(
      "RaccoonRequest",
      (batch, pos) =>
      {
        ClickableTextureComponent icon = _component.Value;
        icon.bounds.X = pos.X;
        icon.bounds.Y = pos.Y;
        icon.texture = _icon;
        icon.draw(batch);
      },
      batch =>
      {
        if (AndroidHud.IsHovered(_component.Value))
        {
          IClickableMenu.drawHoverText(batch, I18n.RaccoonNewRequest(), Game1.smallFont);
        }
      }
    );
  }
}
