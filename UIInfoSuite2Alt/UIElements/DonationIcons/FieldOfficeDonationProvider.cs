using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using UIInfoSuite2Alt.Infrastructure.Extensions;

namespace UIInfoSuite2Alt.UIElements.DonationIcons;

/// <summary>Island Field Office (Professor Snail): shows when an item is a still-needed fossil bone.</summary>
internal class FieldOfficeDonationProvider : IDonationIconProvider
{
  private (Texture2D texture, Rectangle sourceRect)? _icon;
  private bool _iconInitialized;

  private static IslandFieldOffice? Office =>
    Game1.getLocationFromName("IslandFieldOffice") as IslandFieldOffice;

  // The office is only reachable once the boat is repaired; don't nag before that.
  public bool IsAvailable =>
    Context.IsWorldReady && Game1.MasterPlayer.hasOrWillReceiveMail("willyBoatFixed");

  public bool NeedsDonation(Item item)
  {
    IslandFieldOffice? office = Office;
    if (office == null)
    {
      return false;
    }

    // Mirrors FieldOfficeMenu.highlightBones() from the game code
    return item.QualifiedItemId switch
    {
      "(O)820" => !office.piecesDonated[5],
      "(O)821" => !office.piecesDonated[4],
      "(O)822" => !office.piecesDonated[3],
      // Fossilized Leg fills two slots
      "(O)823" => !office.piecesDonated[0] || !office.piecesDonated[2],
      "(O)824" => !office.piecesDonated[1],
      "(O)825" => !office.piecesDonated[8],
      // Snake Vertebrae fills two slots
      "(O)826" => !office.piecesDonated[7] || !office.piecesDonated[6],
      "(O)827" => !office.piecesDonated[9],
      "(O)828" => !office.piecesDonated[10],
      _ => false,
    };
  }

  public (Texture2D texture, Rectangle sourceRect)? GetIcon()
  {
    if (_iconInitialized)
    {
      return _icon;
    }

    _iconInitialized = true;

    NPC? snail = Game1.getCharacterFromName("Professor Snail");
    if (snail == null)
    {
      ModEntry.MonitorObject.Log(
        "FieldOfficeDonationProvider: Professor Snail not found, creating fallback NPC",
        LogLevel.Warn
      );
      snail = new NPC
      {
        Name = "Professor Snail",
        Age = 0,
        Sprite = new AnimatedSprite("Characters\\SafariGuy"),
      };
    }

    _icon = (snail.Sprite.Texture, snail.GetHeadShot());
    return _icon;
  }
}
