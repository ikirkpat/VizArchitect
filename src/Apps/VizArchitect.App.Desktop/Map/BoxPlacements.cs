using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where each box sits on the map, in map units, while the system is open. Top boxes keep their
/// spot when the box list changes, and when they're expanded or collapsed; a top box that leaves
/// the list (such as one the user hid) gets its spot back if it returns. Only boxes with no spot
/// are placed. Boxes inside an expanded box are placed inside it by <see cref="NestedBoxLayout"/>,
/// keyed by their own full keys, and keep their spots inside it the same way. Any box can be moved:
/// a top box anywhere, a box inside an expanded box within that box. Spots are never saved.
/// </summary>
public sealed class BoxPlacements
{
  /// <summary>The gap between the map's edge and the boxes the layout places.</summary>
  public const double MapMargin = 24;

  /// <summary>
  /// The gap the layout leaves between the boxes in the scope looked at, laid out at the top, and
  /// the boxes from elsewhere below them: three times the gap between layers of linked boxes.
  /// </summary>
  public const double ScopeGap = 3 * BoxLayout.LayerSpacing;

  /// <summary>The usual size of a box, and the smallest: a box grows to fit longer text.</summary>
  public static readonly Size BoxSize = new Size(180, 64);

  private const double GapBelowPlacedBoxes = 40;

  private readonly BoxLayout boxLayout = new BoxLayout();
  private readonly NestedBoxLayout nestedLayout;
  private Dictionary<string, Rect> spots = new Dictionary<string, Rect>();
  private Dictionary<string, Rect> allSpots = new Dictionary<string, Rect>();
  private Dictionary<string, Rect> goneSpots = new Dictionary<string, Rect>();
  private IReadOnlyList<MapBoxViewModel> lastBoxes = Array.Empty<MapBoxViewModel>();
  private IReadOnlyList<LayoutEdge> lastEdges = Array.Empty<LayoutEdge>();
  private Point? rightClickSpot;

  /// <summary>
  /// Creates placements whose closed boxes are the size <paramref name="closedSizeOf"/> gives, or
  /// the usual size when it's null.
  /// </summary>
  /// <param name="closedSizeOf">How big a box is when closed: big enough for its text.</param>
  public BoxPlacements(Func<MapBoxViewModel, Size>? closedSizeOf = null)
  {
    nestedLayout = new NestedBoxLayout(closedSizeOf);
  }

  /// <summary>
  /// Every box's bounds, in map units, keyed by the box's key, boxes inside expanded ones included.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> All => allSpots;

  /// <summary>
  /// Catches up with the box list: boxes already placed keep their spot (a box whose key just
  /// changed keeps its previous key's spot), boxes that are gone leave the map but their spots are
  /// kept for if they come back, and new boxes are placed.
  /// </summary>
  /// <param name="boxes">Every box on the level.</param>
  /// <param name="links">The links between them, so new boxes are laid out in layers.</param>
  public void Sync(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlyList<LayoutEdge>? links = null)
  {
    IReadOnlyList<LayoutEdge> edges = links ?? Array.Empty<LayoutEdge>();
    lastEdges = edges;
    nestedLayout.Reset(edges);

    Dictionary<string, Rect> keptSpots = new Dictionary<string, Rect>();
    List<MapBoxViewModel> unplacedBoxes = new List<MapBoxViewModel>();
    foreach (MapBoxViewModel box in boxes)
    {
      Size size = nestedLayout.SizeOf(box);
      Rect? knownSpot = KnownSpotOf(box);
      if (knownSpot is not null)
      {
        keptSpots.Add(box.Key, new Rect(knownSpot.Value.TopLeft, size));
        continue;
      }

      if (rightClickSpot is not null)
      {
        keptSpots.Add(box.Key, new Rect(rightClickSpot.Value, size));
        rightClickSpot = null;
        continue;
      }

      unplacedBoxes.Add(box);
    }

    RememberGoneSpots(keptSpots);
    spots = keptSpots;
    LayOut(unplacedBoxes, edges);
    lastBoxes = boxes;
    PlaceInsideBoxes();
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
  /// Moves a box so its top-left corner is at <paramref name="topLeft"/>. A box inside an expanded
  /// box stays within that box's content area, and the box grows to fit it.
  /// </summary>
  public void Move(string key, Point topLeft)
  {
    if (!spots.ContainsKey(key) && nestedLayout.MoveChild(key, topLeft))
    {
      ResizeTopBoxes();
      PlaceInsideBoxes();
      return;
    }

    Size size = spots.TryGetValue(key, out Rect spot) ? spot.Size : BoxSize;
    spots[key] = new Rect(topLeft, size);
    PlaceInsideBoxes();
  }

  /// <summary>
  /// The key of the innermost box under a map point, or null if there's none.
  /// </summary>
  public string? BoxAt(Point mapPoint)
  {
    string? innermost = null;
    double innermostArea = double.MaxValue;
    foreach (KeyValuePair<string, Rect> spot in allSpots)
    {
      double area = spot.Value.Width * spot.Value.Height;
      if (spot.Value.Contains(mapPoint) && area < innermostArea)
      {
        innermost = spot.Key;
        innermostArea = area;
      }
    }

    return innermost;
  }

  /// <summary>
  /// Whether a box has a spot, so it can be dragged: a top box, or one inside an expanded box.
  /// </summary>
  public bool CanMove(string key) => allSpots.ContainsKey(key);

  /// <summary>
  /// Forgets every spot, and any right-click spot, so the next <see cref="Sync"/> lays out every
  /// box again.
  /// </summary>
  public void Clear()
  {
    spots = new Dictionary<string, Rect>();
    allSpots = new Dictionary<string, Rect>();
    goneSpots = new Dictionary<string, Rect>();
    rightClickSpot = null;
    nestedLayout.ForgetChildSpots();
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

    if (goneSpots.Remove(box.Key, out Rect goneSpot))
    {
      return goneSpot;
    }

    return null;
  }

  private void RememberGoneSpots(Dictionary<string, Rect> keptSpots)
  {
    foreach (KeyValuePair<string, Rect> spot in spots.Where(candidate => !keptSpots.ContainsKey(candidate.Key)))
    {
      goneSpots[spot.Key] = spot.Value;
    }
  }

  // New boxes in the scope looked at are laid out first, at the top, so they're easy to find; the
  // rest go below them, past a wider gap. Links between the two groups don't shape either layout.
  private void LayOut(List<MapBoxViewModel> unplacedBoxes, IReadOnlyList<LayoutEdge> edges)
  {
    if (unplacedBoxes.Count == 0)
    {
      return;
    }

    List<MapBoxViewModel> inScope = unplacedBoxes.Where(box => box.Ownership == BoxOwnership.Owned).ToList();
    List<MapBoxViewModel> others = unplacedBoxes.Where(box => box.Ownership != BoxOwnership.Owned).ToList();

    Vector offset = LayoutOffset();
    double scopeBottom = LayOutGroup(inScope, edges, offset);
    if (inScope.Count > 0)
    {
      offset = new Vector(MapMargin, scopeBottom + ScopeGap);
    }

    LayOutGroup(others, edges, offset);
  }

  // Lays out one group of boxes from an offset, and gives the bottom of the lowest one.
  private double LayOutGroup(List<MapBoxViewModel> boxes, IReadOnlyList<LayoutEdge> edges, Vector offset)
  {
    List<LayoutBox> layoutBoxes = boxes
      .Select(box => new LayoutBox(box.Key, nestedLayout.SizeOf(box)))
      .ToList();

    IReadOnlyDictionary<string, Rect> layout = boxLayout.Layout(layoutBoxes, edges);
    double bottom = offset.Y;
    foreach (KeyValuePair<string, Rect> entry in layout)
    {
      Rect spot = entry.Value.Translate(offset);
      spots.Add(entry.Key, spot);
      bottom = Math.Max(bottom, spot.Bottom);
    }

    return bottom;
  }

  // A moved child can make its expanded box, and the boxes holding it, bigger.
  private void ResizeTopBoxes()
  {
    nestedLayout.Reset(lastEdges);
    foreach (MapBoxViewModel box in lastBoxes.Where(candidate => spots.ContainsKey(candidate.Key)))
    {
      Size size = nestedLayout.SizeOf(box);
      spots[box.Key] = new Rect(spots[box.Key].TopLeft, size);
    }
  }

  // Every top box where it is, and every box inside an expanded one where it belongs inside it.
  private void PlaceInsideBoxes()
  {
    Dictionary<string, Rect> placed = new Dictionary<string, Rect>(spots);
    foreach (MapBoxViewModel box in lastBoxes.Where(candidate => spots.ContainsKey(candidate.Key)))
    {
      nestedLayout.AddSpots(placed, box, spots[box.Key].TopLeft);
    }

    allSpots = placed;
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
