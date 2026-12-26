using Avalonia;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where each box sits on the map, in map units, while the system is open. Top boxes keep their
/// spot when the box list changes, and when they're expanded or collapsed; a top box that leaves
/// the list (such as one the user hid) gets its spot back if it returns. Only boxes with no spot
/// are placed. Boxes inside an expanded box are placed inside it by <see cref="NestedBoxLayout"/>,
/// keyed by their own full keys, and keep their spots inside it the same way. Any box can be moved:
/// a top box anywhere, a box inside an expanded box within that box. These spots are never saved.
/// A region goes where it was saved, or is placed like any other box if it wasn't; what's in it is
/// placed by <see cref="RegionSpots"/>.
/// </summary>
public sealed class BoxPlacements
{
  /// <summary>The gap between the map's edge and the boxes the layout places.</summary>
  public const double MapMargin = 24;

  /// <summary>The gap the layout leaves between two groups of boxes from outside the scope.</summary>
  public const double GroupGap = 90;

  /// <summary>
  /// The gap the layout leaves between the boxes in the scope looked at, laid out first, and the
  /// groups from elsewhere after them: three times the gap between those groups.
  /// </summary>
  public const double ScopeGap = 3 * GroupGap;

  /// <summary>The usual size of a box, and the smallest: a box grows to fit longer text.</summary>
  public static readonly Size BoxSize = new Size(180, 64);

  private const double GapBelowPlacedBoxes = 40;

  private static readonly IReadOnlySet<string> NoFolds = new HashSet<string>();

  private readonly GroupLayout groupLayout = new GroupLayout();
  private readonly NestedBoxLayout nestedLayout;
  private readonly RegionSpots regions;
  private Dictionary<string, Rect> spots = new Dictionary<string, Rect>();
  private Dictionary<string, Rect> allSpots = new Dictionary<string, Rect>();
  private Dictionary<string, Rect> goneSpots = new Dictionary<string, Rect>();
  private Dictionary<string, Rect> freeSpots = new Dictionary<string, Rect>();
  private readonly Dictionary<string, DraggedRegion> draggedRegions = new Dictionary<string, DraggedRegion>();
  private Vector draggedDistance;
  private IReadOnlyList<MapBoxViewModel> lastBoxes = Array.Empty<MapBoxViewModel>();
  private IReadOnlyList<MapBoxViewModel> lastHiddenLayers = Array.Empty<MapBoxViewModel>();
  private Point? rightClickSpot;
  private LayoutOrientation orientation = LayoutOrientation.TopToBottom;
  private bool isFlow;

  /// <summary>
  /// Creates placements whose closed boxes are the size <paramref name="closedSizeOf"/> gives, or
  /// the usual size when it's null.
  /// </summary>
  /// <param name="closedSizeOf">How big a box is when closed: big enough for its text. For a region, how big its name is.</param>
  public BoxPlacements(Func<MapBoxViewModel, Size>? closedSizeOf = null)
  {
    nestedLayout = new NestedBoxLayout(closedSizeOf);
    regions = new RegionSpots(closedSizeOf ?? (region => BoxSize), nestedLayout);
  }

  /// <summary>
  /// Which way boxes are laid out. Changing it forgets every spot, so the next sync lays every box
  /// out again that way.
  /// </summary>
  public LayoutOrientation Orientation
  {
    get => orientation;
    set
    {
      if (value == orientation)
      {
        return;
      }

      orientation = value;
      nestedLayout.Orientation = value;
      Clear();
    }
  }

  /// <summary>
  /// Every box's bounds, in map units, keyed by the box's key, boxes inside expanded ones included.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> All => allSpots;

  /// <summary>
  /// The level's regions: their outlines and where their names are.
  /// </summary>
  public RegionSpots Regions => regions;

  /// <summary>
  /// Catches up with the box list: boxes already placed keep their spot (a box whose key just
  /// changed keeps its previous key's spot), boxes that are gone leave the map but their spots are
  /// kept for if they come back, and new boxes are placed.
  /// </summary>
  /// <param name="boxes">Every box on the level.</param>
  public void Sync(IReadOnlyList<MapBoxViewModel> boxes)
  {
    Sync(boxes, NoFolds);
  }

  /// <summary>
  /// Catches up with the box list as <see cref="Sync(IReadOnlyList{MapBoxViewModel})"/> does, laying
  /// out each run of folded boxes as one box: the run's last level gets the whole box, and each
  /// level above it gets its line in the box's header as its spot.
  /// </summary>
  /// <param name="boxes">Every box on the level.</param>
  /// <param name="foldedKeys">The keys of the boxes that fold into their only child, from <see cref="BoxFolding"/>.</param>
  public void Sync(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlySet<string> foldedKeys)
  {
    Sync(boxes, foldedKeys, Array.Empty<MapBoxViewModel>());
  }

  /// <summary>
  /// Catches up with the box list, folding boxes and keeping the room of hidden onion layers.
  /// </summary>
  /// <param name="boxes">Every box on the level.</param>
  /// <param name="foldedKeys">The keys of the boxes that fold into their only child, from <see cref="BoxFolding"/>.</param>
  /// <param name="hiddenLayers">The level's hidden onion layers. Their room stays empty.</param>
  public void Sync(
    IReadOnlyList<MapBoxViewModel> boxes,
    IReadOnlySet<string> foldedKeys,
    IReadOnlyList<MapBoxViewModel> hiddenLayers)
  {
    isFlow = false;
    IReadOnlyDictionary<string, Point> centers = RegionCenters();
    nestedLayout.UseFolds(foldedKeys);
    regions.Measure(boxes, hiddenLayers);
    freeSpots = new Dictionary<string, Rect>();
    draggedRegions.Clear();

    Dictionary<string, Rect> keptSpots = new Dictionary<string, Rect>();
    List<MapBoxViewModel> unplacedBoxes = new List<MapBoxViewModel>();
    foreach (MapBoxViewModel box in boxes.Concat(hiddenLayers).Where(candidate => !regions.Holds(candidate.Key)))
    {
      Size size = SizeOf(box);
      if (regions.SavedTopLeftOf(box) is Point savedTopLeft)
      {
        keptSpots.Add(box.Key, new Rect(savedTopLeft, size));
        ForgetRightClickSpotOf(box);
        continue;
      }

      Rect? knownSpot = KnownSpotOf(box);
      if (knownSpot is not null)
      {
        Point topLeft = centers.TryGetValue(box.Key, out Point center) ? regions.TopLeftAround(box.Key, center) : knownSpot.Value.TopLeft;
        keptSpots.Add(box.Key, new Rect(topLeft, size));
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
    LayOut(unplacedBoxes);
    lastBoxes = boxes;
    lastHiddenLayers = hiddenLayers;
    PlaceInsideBoxes();
  }

  /// <summary>
  /// Catches up with a method flow's boxes: nodes already placed keep their spot, new nodes go
  /// where <see cref="FlowTreeLayout"/> puts them, and each class box is framed around its
  /// members wherever they are.
  /// </summary>
  /// <param name="boxes">Every box on the method flow level: its nodes and its class boxes.</param>
  public void SyncFlow(IReadOnlyList<MapBoxViewModel> boxes)
  {
    isFlow = true;
    nestedLayout.Reset();
    regions.Measure(Array.Empty<MapBoxViewModel>(), Array.Empty<MapBoxViewModel>());
    regions.StartPlacing();

    List<MapBoxViewModel> nodes = boxes.Where(box => box.FlowPath is not null).ToList();
    Dictionary<string, Rect> keptSpots = new Dictionary<string, Rect>();
    bool hasNewNodes = false;
    foreach (MapBoxViewModel node in nodes)
    {
      Rect? knownSpot = KnownSpotOf(node);
      if (knownSpot is null)
      {
        hasNewNodes = true;
        continue;
      }

      keptSpots.Add(node.Key, new Rect(knownSpot.Value.TopLeft, nestedLayout.SizeOf(node)));
    }

    RememberGoneSpots(keptSpots);
    spots = keptSpots;
    lastBoxes = boxes;
    lastHiddenLayers = Array.Empty<MapBoxViewModel>();
    if (hasNewNodes)
    {
      LayOutFlow(nodes);
    }

    FrameClassBoxes();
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
  /// box stays within that box's content area, and the box grows to fit it. A level of a folded box
  /// moves the whole folded box by the same distance. A box a region holds stays where the region
  /// puts it.
  /// </summary>
  public void Move(string key, Point topLeft)
  {
    if (isFlow)
    {
      MoveInFlow(key, topLeft);
      return;
    }

    string top = ChainTopOf(key);
    if (top != key && allSpots.TryGetValue(key, out Rect level) && allSpots.TryGetValue(top, out Rect topSpot))
    {
      Point topTopLeft = topSpot.TopLeft + (topLeft - level.TopLeft);
      Move(top, topTopLeft);
      return;
    }

    if (!spots.ContainsKey(key) && nestedLayout.MoveChild(key, topLeft))
    {
      ResizeTopBoxes();
      PlaceInsideBoxes();
      return;
    }

    if (regions.Holds(key))
    {
      return;
    }

    Size size = spots.TryGetValue(key, out Rect spot) ? spot.Size : BoxSize;
    spots[key] = new Rect(topLeft, size);
    PlaceInsideBoxes();
  }

  /// <summary>
  /// Moves every box in <paramref name="keys"/> by <paramref name="delta"/>, for a drag of several
  /// selected boxes. A box inside another one that moves goes along with it, so it isn't moved twice.
  /// </summary>
  /// <param name="keys">The keys of the boxes dragged.</param>
  /// <param name="delta">How far they're dragged, in map units.</param>
  public void MoveAll(IReadOnlyCollection<string> keys, Vector delta)
  {
    HashSet<string> carried = lastBoxes
      .SelectMany(box => box.WithDescendants())
      .Where(box => keys.Contains(box.Key))
      .SelectMany(box => box.WithDescendants().Skip(1))
      .Select(box => box.Key)
      .ToHashSet();
    foreach (string key in keys.Where(key => !carried.Contains(key) && allSpots.ContainsKey(key)))
    {
      Move(key, allSpots[key].TopLeft + delta);
    }
  }

  /// <summary>
  /// Moves boxes by <paramref name="delta"/> without keeping them inside the box that holds them,
  /// so a package can be dragged out of its group's box. Where they're dragged to lasts until the
  /// next <see cref="Sync"/> or <see cref="ForgetFreeSpots"/>.
  /// </summary>
  /// <param name="keys">The keys of the boxes dragged.</param>
  /// <param name="delta">How far they're dragged, in map units.</param>
  public void DragFree(IReadOnlyCollection<string> keys, Vector delta)
  {
    foreach (string key in keys.Where(allSpots.ContainsKey))
    {
      freeSpots[key] = allSpots[key].Translate(delta);
    }

    PlaceInsideBoxes();
  }

  /// <summary>
  /// Drags regions out of what holds them, with everything in them, this far from where they were when
  /// the drag started. That lasts until the next <see cref="Sync"/> or <see cref="ForgetFreeSpots"/>.
  /// </summary>
  /// <param name="keys">The keys of the regions dragged.</param>
  /// <param name="distance">How far they've been dragged in all, in map units.</param>
  public void DragRegions(IReadOnlyCollection<string> keys, Vector distance)
  {
    regions.Settle();
    foreach (string key in keys.Where(key => !draggedRegions.ContainsKey(key)))
    {
      draggedRegions[key] = regions.PickUp(key, allSpots);
    }

    draggedDistance = distance;
    PlaceInsideBoxes();
  }

  /// <summary>
  /// Arranges regions another way on screen, for a drag that sizes, turns or reorders them. A region
  /// that isn't in another keeps its center. That lasts until the next <see cref="Sync"/>.
  /// </summary>
  /// <param name="trial">How to arrange them; null to go back to how they're saved.</param>
  public void TryRegions(RegionTrial? trial)
  {
    IReadOnlyDictionary<string, Point> centers = RegionCenters();
    regions.Try(trial);
    ResizeRegions(centers);
    PlaceInsideBoxes();
  }

  /// <summary>
  /// Puts boxes dragged with <see cref="DragFree"/> or <see cref="DragRegions"/> back where they belong,
  /// and regions back to how they're saved, for a drag that changed nothing.
  /// </summary>
  public void ForgetFreeSpots()
  {
    freeSpots = new Dictionary<string, Rect>();
    draggedRegions.Clear();
    if (regions.IsTrying)
    {
      TryRegions(null);
    }

    regions.Unsettle();
    PlaceInsideBoxes();
  }

  /// <summary>
  /// The key of the innermost box under a map point, or null if there's none. A region is only
  /// under the points in its outline, so not in its middle.
  /// </summary>
  /// <param name="mapPoint">The point.</param>
  /// <param name="except">A box to look past, such as one being dragged; null for none.</param>
  public string? BoxAt(Point mapPoint, string? except = null)
  {
    string? innermost = null;
    double innermostArea = double.MaxValue;
    foreach (KeyValuePair<string, Rect> spot in allSpots.Where(spot => spot.Key != except))
    {
      bool isRegion = regions.Outlines.TryGetValue(spot.Key, out RegionOutline? outline);
      double area = isRegion ? outline!.Area : spot.Value.Width * spot.Value.Height;
      bool isUnderPoint = spot.Value.Contains(mapPoint) && (!isRegion || outline!.Contains(mapPoint));
      if (isUnderPoint && area < innermostArea)
      {
        innermost = spot.Key;
        innermostArea = area;
      }
    }

    return innermost;
  }

  /// <summary>
  /// What a line to or from a box meets: its bounds, or a region's outline.
  /// </summary>
  public LinkSpot LinkSpotOf(string key)
  {
    if (regions.Outlines.TryGetValue(key, out RegionOutline? outline))
    {
      return LinkSpot.ForRegion(outline, regions.Names[key]);
    }

    return LinkSpot.ForBox(allSpots[key]);
  }

  /// <summary>
  /// The keys of the boxes lying wholly inside an area of the map, at every open depth: a box
  /// inside an expanded box counts, one inside a closed box isn't shown, so it doesn't.
  /// </summary>
  /// <param name="area">The area, in map units.</param>
  public IReadOnlyList<string> BoxesInside(Rect area)
  {
    return allSpots
      .Where(spot => area.Contains(spot.Value))
      .Select(spot => spot.Key)
      .ToList();
  }

  /// <summary>
  /// Whether a box's spot is its line in a folded box's header: it's a level of a folded box, but
  /// not the last, which owns the whole box.
  /// </summary>
  public bool IsLabelLine(string key)
  {
    FoldedChain? chain = FoldedChainOf(key);
    return chain is not null && chain.Last != key;
  }

  /// <summary>
  /// The folded box a box is a level of, as it was last laid out, or null when it isn't folded.
  /// </summary>
  public FoldedChain? FoldedChainOf(string key) => nestedLayout.FoldedChainOf(key);

  /// <summary>
  /// The room at the top of an expanded box for its text, as it was last laid out: taller for the
  /// last level of a folded box, one line per level.
  /// </summary>
  public double HeaderHeightOf(MapBoxViewModel box) => nestedLayout.HeaderHeightOf(box);

  /// <summary>
  /// Whether a box has a spot, so it can be dragged: a top box, or one inside an expanded box.
  /// </summary>
  public bool CanMove(string key) => allSpots.ContainsKey(key);

  /// <summary>
  /// Takes where another window's same level put each box, so the next <see cref="Sync"/> places
  /// them there. The two are separate from then on.
  /// </summary>
  public void CopyFrom(BoxPlacements other)
  {
    orientation = other.orientation;
    isFlow = other.isFlow;
    spots = new Dictionary<string, Rect>(other.spots);
    allSpots = new Dictionary<string, Rect>(other.allSpots);
    goneSpots = new Dictionary<string, Rect>(other.goneSpots);
    freeSpots = new Dictionary<string, Rect>();
    rightClickSpot = null;
    nestedLayout.CopyFrom(other.nestedLayout);
  }

  /// <summary>
  /// Forgets every spot, and any right-click spot, so the next <see cref="Sync"/> lays out every
  /// box again.
  /// </summary>
  public void Clear()
  {
    spots = new Dictionary<string, Rect>();
    allSpots = new Dictionary<string, Rect>();
    goneSpots = new Dictionary<string, Rect>();
    freeSpots = new Dictionary<string, Rect>();
    draggedRegions.Clear();
    rightClickSpot = null;
    nestedLayout.ForgetChildSpots();
  }

  // The key of the top level of the folded box a box is a level of, or the box's own key when it
  // isn't folded: the top level's spot is where the folded box sits.
  private string ChainTopOf(string key)
  {
    FoldedChain? chain = FoldedChainOf(key);
    if (chain is null)
    {
      return key;
    }

    return chain.Top;
  }

  // A region that isn't in another takes the room its outline needs; any other box, its own size.
  private Size SizeOf(MapBoxViewModel box)
  {
    return box.IsRegion ? regions.SizeOf(box.Key) : nestedLayout.SizeOf(box);
  }

  // A region just added by hand was saved where it was right-clicked, so no other box goes there.
  private void ForgetRightClickSpotOf(MapBoxViewModel box)
  {
    if (!spots.ContainsKey(box.Key))
    {
      rightClickSpot = null;
    }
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

  // New boxes in the scope looked at are laid out first, so they're easy to find, then one group
  // per build unit (or package) they come from, nearest the scope first, each past a gap: a wide
  // one after the scope, a narrower one between the rest.
  private void LayOut(List<MapBoxViewModel> unplacedBoxes)
  {
    if (unplacedBoxes.Count == 0)
    {
      return;
    }

    List<IGrouping<GroupKey, MapBoxViewModel>> grouped = unplacedBoxes
      .GroupBy(GroupKeyOf)
      .OrderBy(group => group.Key.Distance)
      .ThenBy(group => group.Key.Name, StringComparer.Ordinal)
      .ToList();

    List<LayoutGroup> groups = new List<LayoutGroup>();
    foreach (IGrouping<GroupKey, MapBoxViewModel> group in grouped)
    {
      List<LayoutBox> boxes = group.Select(box => new LayoutBox(box.Key, SizeOf(box))).ToList();
      bool isRightAfterTheScope = groups.Count == 1 && grouped[0].Key.Distance == ScopeDistance.InScope;
      double gap = GroupGap;
      if (isRightAfterTheScope)
      {
        gap = ScopeGap;
      }

      groups.Add(new LayoutGroup(boxes, gap));
    }

    IReadOnlyDictionary<string, Rect> layout = groupLayout.Layout(groups, orientation);
    Vector offset = LayoutOffset();
    foreach (KeyValuePair<string, Rect> entry in layout)
    {
      spots.Add(entry.Key, entry.Value.Translate(offset));
    }
  }

  // Every box in the scope is in one group; outside it, each build unit or package is its own.
  private static GroupKey GroupKeyOf(MapBoxViewModel box)
  {
    if (box.Distance == ScopeDistance.InScope)
    {
      return new GroupKey(ScopeDistance.InScope, string.Empty);
    }

    return new GroupKey(box.Distance, box.LayoutGroupKey);
  }

  // A moved child can make its expanded box, and the boxes holding it, bigger.
  private void ResizeTopBoxes()
  {
    IReadOnlyDictionary<string, Point> centers = RegionCenters();
    nestedLayout.Reset();
    regions.Measure(lastBoxes, lastHiddenLayers);
    ResizeRegions(centers);
    foreach (MapBoxViewModel box in lastBoxes.Where(candidate => !candidate.IsRegion && spots.ContainsKey(candidate.Key)))
    {
      Size size = SizeOf(box);
      spots[box.Key] = new Rect(spots[box.Key].TopLeft, size);
    }
  }

  // Where the center of each region that isn't in another is, by box key. A hidden onion layer has one too.
  private IReadOnlyDictionary<string, Point> RegionCenters()
  {
    return regions.Outlines
      .Select(region => KeyValuePair.Create(region.Key, region.Value.Pose.Center))
      .Concat(regions.HiddenCenters)
      .Where(region => spots.ContainsKey(region.Key))
      .ToDictionary(region => region.Key, region => region.Value);
  }

  // A region that gets another size grows or shrinks around its center.
  private void ResizeRegions(IReadOnlyDictionary<string, Point> centers)
  {
    foreach ((string key, Point center) in centers)
    {
      spots[key] = new Rect(regions.TopLeftAround(key, center), regions.SizeOf(key));
    }
  }

  // Every top box where it is, every box inside an expanded one where it belongs inside it, and
  // every box being dragged free where it's dragged to.
  private void PlaceInsideBoxes()
  {
    if (isFlow)
    {
      FrameClassBoxes();
      return;
    }

    Dictionary<string, Rect> placed = new Dictionary<string, Rect>(spots);
    regions.StartPlacing();
    foreach (MapBoxViewModel box in lastBoxes.Concat(lastHiddenLayers).Where(candidate => spots.ContainsKey(candidate.Key)))
    {
      Point topLeft = spots[box.Key].TopLeft;
      if (box.IsRegion)
      {
        placed.Remove(box.Key);
        regions.AddSpots(placed, box.Key, topLeft);
      }
      else
      {
        nestedLayout.AddSpots(placed, box, topLeft);
      }
    }

    foreach (KeyValuePair<string, Rect> freeSpot in freeSpots)
    {
      placed[freeSpot.Key] = freeSpot.Value;
    }

    foreach (DraggedRegion dragged in draggedRegions.Values)
    {
      regions.Carry(placed, dragged, draggedDistance);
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

  // Lays the whole flow out as a tree, and gives each node not placed yet its spot in it, with room
  // above for a class frame's header.
  private void LayOutFlow(List<MapBoxViewModel> nodes)
  {
    List<LayoutBox> laid = nodes.Select(node => new LayoutBox(node.Key, nestedLayout.SizeOf(node))).ToList();
    IReadOnlyDictionary<string, Rect> tree = new FlowTreeLayout().Lay(laid, orientation);
    Vector offset = new Vector(MapMargin, MapMargin + FlowTreeLayout.FrameHeaderHeight + FlowTreeLayout.FramePadding);
    foreach (MapBoxViewModel node in nodes.Where(candidate => !spots.ContainsKey(candidate.Key)))
    {
      spots[node.Key] = tree[node.Key].Translate(offset);
    }
  }

  // Every node where it is, and each class box framed around its members.
  private void FrameClassBoxes()
  {
    Dictionary<string, Rect> placed = new Dictionary<string, Rect>(spots);
    foreach (MapBoxViewModel frame in lastBoxes.Where(box => box.Shape == BoxShape.ClassBox))
    {
      List<Rect> members = lastBoxes
        .Where(box => box.ClassBoxId == frame.Key && spots.ContainsKey(box.Key))
        .Select(box => spots[box.Key])
        .ToList();

      if (members.Count > 0)
      {
        placed[frame.Key] = FlowTreeLayout.FrameAround(members);
      }
    }

    allSpots = placed;
  }

  // A node takes every node below it with them, so they keep their spots relative to it; a class
  // box takes its members, and every node below them, with it.
  private void MoveInFlow(string key, Point topLeft)
  {
    if (!allSpots.TryGetValue(key, out Rect spot))
    {
      return;
    }

    Vector moved = topLeft - spot.TopLeft;
    List<MapBoxViewModel> movedNodes = lastBoxes
      .Where(box => box.Key == key || box.ClassBoxId == key)
      .Where(box => box.FlowPath is not null)
      .ToList();

    HashSet<string> movedKeys = lastBoxes
      .Where(box => box.FlowPath is string path && movedNodes.Any(node => IsAtOrBelow(path, node.FlowPath!)))
      .Select(box => box.Key)
      .Where(spots.ContainsKey)
      .ToHashSet();

    foreach (string movedKey in movedKeys)
    {
      spots[movedKey] = spots[movedKey].Translate(moved);
    }

    FrameClassBoxes();
  }

  // Whether a node's path is the given node's own or one below it: a child's path is its
  // parent's, then its branch and place.
  private static bool IsAtOrBelow(string path, string nodePath)
  {
    return path == nodePath || path.StartsWith(nodePath + ".", StringComparison.Ordinal);
  }

  // Which group a box is laid out in: how far from the scope, and whose it is.
  private sealed record GroupKey(ScopeDistance Distance, string Name);
}
