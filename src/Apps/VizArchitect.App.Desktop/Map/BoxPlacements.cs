using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where each box sits on the map, in map units, while the system is open. Boxes keep their spot
/// when the box list changes; only boxes with no spot are placed by <see cref="BoxLayout"/>.
/// Spots are never saved.
/// </summary>
public sealed class BoxPlacements
{
  /// <summary>The gap between the map's edge and the boxes the layout places.</summary>
  public const double MapMargin = 24;

  /// <summary>The size of every box.</summary>
  public static readonly Size BoxSize = new Size(180, 64);

  private const double GapBelowPlacedBoxes = 40;

  private readonly BoxLayout boxLayout = new BoxLayout();
  private Dictionary<string, Rect> spots = new Dictionary<string, Rect>();
  private Point? rightClickSpot;

  /// <summary>
  /// Every box's bounds, in map units, keyed by the box's key.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> All => spots;

  /// <summary>
  /// Catches up with the box list: boxes already placed keep their spot (a box whose key just
  /// changed keeps its previous key's spot), boxes that are gone are forgotten, and new boxes are
  /// placed.
  /// </summary>
  /// <param name="boxes">Every box on the level.</param>
  /// <param name="links">The links between them, so new boxes are laid out in layers.</param>
  public void Sync(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlyList<LayoutEdge>? links = null)
  {
    Dictionary<string, Rect> keptSpots = new Dictionary<string, Rect>();
    List<MapBoxViewModel> unplacedBoxes = new List<MapBoxViewModel>();
    foreach (MapBoxViewModel box in boxes)
    {
      Rect? knownSpot = KnownSpotOf(box);
      if (knownSpot is not null)
      {
        keptSpots.Add(box.Key, knownSpot.Value);
        continue;
      }

      if (rightClickSpot is not null)
      {
        keptSpots.Add(box.Key, new Rect(rightClickSpot.Value, BoxSize));
        rightClickSpot = null;
        continue;
      }

      unplacedBoxes.Add(box);
    }

    spots = keptSpots;
    IReadOnlyList<LayoutEdge> edges = links ?? Array.Empty<LayoutEdge>();
    LayOut(unplacedBoxes, edges);
  }

  /// <summary>
  /// Puts the next new box with its top-left corner at <paramref name="mapPoint"/>, where the user
  /// right-clicked to add it. Only the first new box after this uses the spot.
  /// </summary>
  public void PlaceNextNewAt(Point mapPoint)
  {
    rightClickSpot = mapPoint;
  }

  /// <summary>
  /// Stops the next new box using the right-click spot, for when the user didn't add one there.
  /// </summary>
  public void ForgetRightClickSpot()
  {
    rightClickSpot = null;
  }

  /// <summary>
  /// Moves a box so its top-left corner is at <paramref name="topLeft"/>.
  /// </summary>
  public void Move(string key, Point topLeft)
  {
    spots[key] = new Rect(topLeft, BoxSize);
  }

  /// <summary>
  /// The key of the box under a map point, or null if there's none.
  /// </summary>
  public string? BoxAt(Point mapPoint)
  {
    foreach (KeyValuePair<string, Rect> spot in spots)
    {
      if (spot.Value.Contains(mapPoint))
      {
        return spot.Key;
      }
    }

    return null;
  }

  /// <summary>
  /// Forgets every spot, and any right-click spot, so the next <see cref="Sync"/> lays out every
  /// box again.
  /// </summary>
  public void Clear()
  {
    spots = new Dictionary<string, Rect>();
    rightClickSpot = null;
  }

  private Rect? KnownSpotOf(MapBoxViewModel box)
  {
    if (spots.TryGetValue(box.Key, out Rect spot))
    {
      return spot;
    }

    if (box.PreviousKey is not null && spots.TryGetValue(box.PreviousKey, out Rect previousSpot))
    {
      return previousSpot;
    }

    return null;
  }

  private void LayOut(List<MapBoxViewModel> unplacedBoxes, IReadOnlyList<LayoutEdge> edges)
  {
    if (unplacedBoxes.Count == 0)
    {
      return;
    }

    List<LayoutBox> layoutBoxes = unplacedBoxes
      .Select(box => new LayoutBox(box.Key, BoxSize))
      .ToList();

    IReadOnlyDictionary<string, Rect> layout = boxLayout.Layout(layoutBoxes, edges);
    Vector offset = LayoutOffset();
    foreach (KeyValuePair<string, Rect> entry in layout)
    {
      spots.Add(entry.Key, entry.Value.Translate(offset));
    }
  }

  // A layout starts at (0, 0), so boxes laid out next to boxes that already have a spot go below
  // them rather than on top of them.
  private Vector LayoutOffset()
  {
    if (spots.Count == 0)
    {
      return new Vector(MapMargin, MapMargin);
    }

    double bottomOfPlacedBoxes = spots.Values.Max(bounds => bounds.Bottom);
    return new Vector(MapMargin, bottomOfPlacedBoxes + GapBelowPlacedBoxes);
  }
}
