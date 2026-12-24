using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Something in a region, and the center of its spot.
/// </summary>
public sealed record PlacedItem(RegionItem Item, Point Center)
{
  /// <summary>The room it takes up at any angle.</summary>
  public LayoutCircle Room => new LayoutCircle(Center, Item.Radius);

  /// <summary>
  /// The room an outline has to hold: all of <see cref="Room"/> when the region is turned, or just its
  /// corners, with the gap to the edge, when it isn't.
  /// </summary>
  public IEnumerable<LayoutCircle> RoomToHold(bool isTurned)
  {
    if (isTurned)
    {
      return new[] { Room };
    }

    return Item.Corners.Select(corner => new LayoutCircle(Center + (Vector)corner, RegionItem.Spacing / 2));
  }
}
