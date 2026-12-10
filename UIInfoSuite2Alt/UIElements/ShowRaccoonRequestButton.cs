using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Characters;
using StardewValley.Menus;
using UIInfoSuite2Alt.Compatibility.Helpers;
using UIInfoSuite2Alt.Infrastructure;

namespace UIInfoSuite2Alt.UIElements;

/// <summary>Adds a button to the inventory page that opens the Raccoon's current request bundle.</summary>
internal class ShowRaccoonRequestButton : IDisposable
{
  private readonly IModHelper _helper;
  private Texture2D? _icon;
  private ClickableTextureComponent? _button;

  public ShowRaccoonRequestButton(IModHelper helper)
  {
    _helper = helper;
  }

  public void Dispose()
  {
    ToggleOption(false);
  }

  public void ToggleOption(bool show)
  {
    _helper.Events.Display.RenderedActiveMenu -= OnRenderedActiveMenu;
    _helper.Events.Input.ButtonPressed -= OnButtonPressed;

    if (show)
    {
      _helper.Events.Display.RenderedActiveMenu += OnRenderedActiveMenu;
      _helper.Events.Input.ButtonPressed += OnButtonPressed;
    }
  }

  public static bool IsRaccoonRequestActive()
  {
    return Context.IsWorldReady
      && Game1.MasterPlayer.mailReceived.Contains("raccoonMovedIn")
      && Game1.netWorldState.Value.SeasonOfCurrentRacconBundle != -1;
  }

  private static InventoryPage? GetInventoryPage()
  {
    IClickableMenu? menu = Game1.activeClickableMenu;
    if (
      menu == null
      || !GameMenuHelper.IsTab(menu, GameMenu.inventoryTab)
      || GameMenuHelper.GetChildMenu(menu) != null
    )
    {
      return null;
    }

    return GameMenuHelper.GetCurrentPage(menu) as InventoryPage;
  }

  private ClickableTextureComponent UpdateButton(InventoryPage page)
  {
    _icon ??= AssetHelper.TryLoadTexture(_helper, "assets/raccoonIcon.png");

    // Sit beside the Junimo bundle button when the page has one, else at the page's top-right
    int x = page.xPositionOnScreen + page.width;
    int y = page.yPositionOnScreen + 96;
    if (page.junimoNoteIcon != null)
    {
      x = page.junimoNoteIcon.bounds.Right + 16;
      y = page.junimoNoteIcon.bounds.Y;
    }

    _button ??= new ClickableTextureComponent(
      "",
      new Rectangle(x, y, 56, 52),
      "",
      I18n.RaccoonRequests(),
      _icon,
      // shortcut: crop assumes the PNG's 4px transparent padding, update if the icon art changes
      new Rectangle(4, 4, 52, 48),
      // Scale the 52x48 frame up to the 56x52 size of the vanilla inventory buttons
      56f / 52f
    );
    _button.bounds.X = x;
    _button.bounds.Y = y;
    return _button;
  }

  private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
  {
    InventoryPage? page = GetInventoryPage();
    if (page == null || !IsRaccoonRequestActive())
    {
      return;
    }

    ClickableTextureComponent button = UpdateButton(page);
    button.draw(e.SpriteBatch);

    // Redraw the cursor on top of the button
    Game1.activeClickableMenu.drawMouse(e.SpriteBatch);

    if (button.containsPoint(Game1.getMouseX(), Game1.getMouseY()))
    {
      IClickableMenu.drawHoverText(e.SpriteBatch, button.hoverText, Game1.dialogueFont);
    }
  }

  private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
  {
    if (e.Button is not (SButton.MouseLeft or SButton.ControllerA))
    {
      return;
    }

    InventoryPage? page = GetInventoryPage();
    if (page == null || _button == null || !IsRaccoonRequestActive())
    {
      return;
    }

    // ButtonPressed runs outside UI mode, so convert to the UI-scaled space the bounds live in
    int mouseX = (int)Utility.ModifyCoordinateForUIScale(Game1.getMouseX());
    int mouseY = (int)Utility.ModifyCoordinateForUIScale(Game1.getMouseY());
    if (!_button.containsPoint(mouseX, mouseY) || !page.readyToClose())
    {
      return;
    }

    // Keep the click from also reaching the menu we're about to replace
    _helper.Input.Suppress(e.Button);
    Game1.playSound("shwip");

    Bundle bundle = Raccoon.GetBundle();
    bundle.depositsAllowed = false;
    Game1.activeClickableMenu = new JunimoNoteMenu(bundle, "LooseSprites\\raccoon_bundle_menu")
    {
      gameMenuTabToReturnTo = GameMenu.inventoryTab,
    };
  }
}
