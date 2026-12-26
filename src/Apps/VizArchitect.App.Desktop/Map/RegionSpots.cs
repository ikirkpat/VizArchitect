using Avalonia;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where the regions on a level are, and everything in them. A region that isn't in another is
/// placed on the map by <see cref="BoxPlacements"/>; <see cref="RegionLayout"/> places the rest
/// inside it. Regions in another's middle go along with it.
/// </summary>
public sealed class RegionSpots
{
  private readonly Func<MapBoxViewModel, Size> nameSizeOf;
  private readonly NestedBoxLayout nestedLayout;
  private readonly Dictionary<string, MeasuredRegion> measured = new Dictionary<string, MeasuredRegion>();
  private readonly Dictionary<string, MapBoxViewModel> nodes = new Dictionary<string, MapBoxViewModel>();
  private readonly HashSet<string> heldKeys = new HashSet<string>();
  private readonly HashSet<string> hiddenKeys = new HashSet<string>();
  private readonly Dictionary<string, Point> hiddenCenters = new Dictionary<string, Point>();
  private readonly Dictionary<string, RegionOutline> outlines = new Dictionary<string, RegionOutline>();
  private readonly Dictionary<string, Rect> names = new Dictionary<string, Rect>();
  private readonly Dictionary<string, MapBoxViewModel> regions = new Dictionary<string, MapBoxViewModel>();
  private readonly Dictionary<string, MapBoxViewModel> middles = new Dictionary<string, MapBoxViewModel>();
  private readonly Dictionary<string, Size> sizesWhenOpen = new Dictionary<string, Size>();
  private IReadOnlyDictionary<string, RegionOutline>? settledOutlines;
  private RegionTrial? trial;

  /// <summary>
  /// Creates the regions' spots.
  /// </summary>
  /// <param name="nameSizeOf">How big a region's name is as drawn.</param>
  /// <param name="nestedLayout">Sizes the nodes in regions, and places what's inside them.</param>
  public RegionSpots(Func<MapBoxViewModel, Size> nameSizeOf, NestedBoxLayout nestedLayout)
  {
    this.nameSizeOf = nameSizeOf;
    this.nestedLayout = nestedLayout;
  }

  /// <summary>Each region's outline on the map, by box key.</summary>
  public IReadOnlyDictionary<string, RegionOutline> Outlines => outlines;

  /// <summary>Where the center of each hidden onion layer is on the map, by box key.</summary>
  public IReadOnlyDictionary<string, Point> HiddenCenters => hiddenCenters;

  /// <summary>
  /// Each region's outline as it's saved, by box key. While another arrangement is tried, this still
  /// tells where the pointer is, so what's under it doesn't change because of the trial.
  /// </summary>
  public IReadOnlyDictionary<string, RegionOutline> SettledOutlines => settledOutlines ?? outlines;

  /// <summary>Where each region's name is on the map, by box key.</summary>
  public IReadOnlyDictionary<string, Rect> Names => names;

  /// <summary>
  /// Sizes the level's regions, and lays out what's in them. Call when the boxes, or the size of
  /// one in a region, change.
  /// </summary>
  /// <param name="boxes">The level's top boxes.</param>
  /// <param name="hiddenLayers">The hidden onion layers among them. They take up their room, but get no spot.</param>
  public void Measure(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlyList<MapBoxViewModel> hiddenLayers)
  {
    measured.Clear();
    nodes.Clear();
    heldKeys.Clear();
    hiddenKeys.Clear();
    regions.Clear();
    middles.Clear();
    settledOutlines = null;
    trial = null;
    List<MapBoxViewModel> withHidden = boxes.Concat(hiddenLayers).ToList();
    NoteHidden(hiddenLayers);
    NoteMiddles(withHidden);
    foreach (MapBoxViewModel region in withHidden.Where(box => box.IsRegion))
    {
      NoteHeld(region);
    }

    foreach (MapBoxViewModel region in regions.Values.Where(region => !heldKeys.Contains(region.Key)))
    {
      measured[region.Key] = MeasuredRegion.Of(ToPlace(region));
    }

    NoteSizesWhenOpen();
  }

  /// <summary>
  /// Lays regions out another way until the next <see cref="Measure"/>. Only the ones the trial, or the
  /// one before it, changes are laid out again.
  /// </summary>
  /// <param name="next">How to arrange them; null to go back to how they're saved.</param>
  public void Try(RegionTrial? next)
  {
    Settle();
    RegionTrial? before = trial;
    HashSet<string> changedKeys = KeysOf(before).Concat(KeysOf(next)).ToHashSet();
    trial = next;
    foreach (string key in measured.Keys.Where(key => KeysMovedWith(key).Any(changedKeys.Contains)).ToList())
    {
      RegionToPlace region = ToPlace(regions[key]);
      measured[key] = IsOnlyTurned(key, before, next) ? measured[key].TurnedTo(region) : MeasuredRegion.Of(region);
    }
  }

  /// <summary>
  /// Keeps the outlines as they are now for <see cref="SettledOutlines"/>, when a drag starts. Does
  /// nothing when they're kept already.
  /// </summary>
  public void Settle() => settledOutlines ??= new Dictionary<string, RegionOutline>(outlines);

  /// <summary>Forgets the kept outlines, when a drag ends with the regions back where they were.</summary>
  public void Unsettle() => settledOutlines = null;

  /// <summary>Whether another arrangement is being tried.</summary>
  public bool IsTrying => trial is not null;

  /// <summary>
  /// The keys of everything that goes along when a region moves, itself first: what's in it, and the
  /// regions in its middle with what's in them.
  /// </summary>
  public IEnumerable<string> KeysMovedWith(string regionKey)
  {
    foreach (MapBoxViewModel box in regions[regionKey].WithDescendants())
    {
      yield return box.Key;
      if (middles.TryGetValue(box.Key, out MapBoxViewModel? middle))
      {
        foreach (string key in KeysMovedWith(middle.Key))
        {
          yield return key;
        }
      }
    }
  }

  /// <summary>The key of the hollow region a region is in the middle of; null for none.</summary>
  public string? OuterOf(string key)
  {
    return middles.Where(pair => pair.Value.Key == key).Select(pair => pair.Key).FirstOrDefault();
  }

  /// <summary>The key of the region in a hollow one's middle; null for none.</summary>
  public string? MiddleOf(string key) => middles.GetValueOrDefault(key)?.Key;

  /// <summary>What the parts of a divided region asked for when it was laid out; null when it isn't divided.</summary>
  public DivisionNeeds? NeedsOf(string key)
  {
    return measured.Values
      .Select(region => region.Placements.Needs.GetValueOrDefault(key))
      .FirstOrDefault(needs => needs is not null);
  }

  /// <summary>Takes note of where a region and everything that goes along with it is.</summary>
  /// <param name="key">The region's box key.</param>
  /// <param name="spots">Every box's bounds.</param>
  public DraggedRegion PickUp(string key, IReadOnlyDictionary<string, Rect> spots)
  {
    List<string> keys = KeysMovedWith(key).ToList();
    return new DraggedRegion(
      keys.Where(outlines.ContainsKey).ToDictionary(moved => moved, moved => outlines[moved]),
      keys.Where(names.ContainsKey).ToDictionary(moved => moved, moved => names[moved]),
      keys.Where(spots.ContainsKey).ToDictionary(moved => moved, moved => spots[moved]));
  }

  /// <summary>
  /// Puts a region that was picked up, and everything with it, this far from where it was.
  /// </summary>
  /// <param name="spots">Every box's bounds, to change.</param>
  /// <param name="dragged">The region.</param>
  /// <param name="distance">How far it's been dragged.</param>
  public void Carry(Dictionary<string, Rect> spots, DraggedRegion dragged, Vector distance)
  {
    foreach ((string key, RegionOutline outline) in dragged.Outlines)
    {
      outlines[key] = outline.At(new RegionPose(outline.Pose.Center + distance, outline.Pose.Rotation));
    }

    foreach ((string key, Rect name) in dragged.Names)
    {
      names[key] = name.Translate(distance);
    }

    foreach ((string key, Rect bounds) in dragged.Boxes)
    {
      spots[key] = bounds.Translate(distance);
    }
  }

  /// <summary>Whether a region holds the box, or is around it, so it has no spot of its own on the map.</summary>
  public bool Holds(string key) => heldKeys.Contains(key);

  /// <summary>How much room a region that isn't in another takes up on the map.</summary>
  public Size SizeOf(string key) => measured[key].Bounds.Size;

  /// <summary>
  /// The top-left corner of a region's room when its center is where it was saved; null for a
  /// region that's placed automatically, or any other box.
  /// </summary>
  public Point? SavedTopLeftOf(MapBoxViewModel box)
  {
    if (box.RegionLook?.Arrangement is not { X: double x, Y: double y })
    {
      return null;
    }

    return TopLeftAround(box.Key, new Point(x, y));
  }

  /// <summary>The top-left corner of a region's room when its center is at a map spot.</summary>
  public Point TopLeftAround(string key, Point center) => center + (Vector)measured[key].Bounds.TopLeft;

  /// <summary>Forgets where regions are drawn, before each is added again.</summary>
  public void StartPlacing()
  {
    outlines.Clear();
    names.Clear();
    hiddenCenters.Clear();
  }

  /// <summary>
  /// Puts a region with the top-left corner of its room at a point, and everything in it where it
  /// belongs. A hidden onion layer, and what's in it, gets no spot.
  /// </summary>
  /// <param name="spots">Every box's bounds, to add to.</param>
  /// <param name="key">The region's box key.</param>
  /// <param name="topLeft">The point.</param>
  public void AddSpots(Dictionary<string, Rect> spots, string key, Point topLeft)
  {
    MeasuredRegion region = measured[key];
    Vector offset = topLeft - region.Bounds.TopLeft;
    foreach ((string regionKey, RegionOutline outline) in region.Placements.Outlines)
    {
      RegionPose pose = outline.Pose;
      if (hiddenKeys.Contains(regionKey))
      {
        hiddenCenters[regionKey] = pose.Center + offset;
        continue;
      }

      RegionOutline onMap = outline.At(new RegionPose(pose.Center + offset, pose.Rotation));
      outlines[regionKey] = onMap;
      spots[regionKey] = BoundsOf(onMap);
    }

    foreach ((string regionKey, Rect name) in region.Placements.Names.Where(name => !hiddenKeys.Contains(name.Key)))
    {
      names[regionKey] = name.Translate(offset);
    }

    foreach ((string nodeKey, Rect node) in region.Placements.Boxes.Where(box => !hiddenKeys.Contains(box.Key)))
    {
      nestedLayout.AddSpots(spots, nodes[nodeKey], node.TopLeft + offset);
    }
  }

  // Notes everything a region holds, down to its nodes. What's inside a node is the node's own.
  private void NoteHeld(MapBoxViewModel region)
  {
    IReadOnlyList<MapBoxViewModel> children = ChildrenOf(region);
    NoteHidden(region.HiddenLayers);
    NoteMiddles(children);
    foreach (MapBoxViewModel child in children)
    {
      heldKeys.Add(child.Key);
      if (child.IsRegion)
      {
        NoteHeld(child);
      }
      else
      {
        nodes[child.Key] = child;
      }
    }
  }

  private void NoteHidden(IReadOnlyList<MapBoxViewModel> hiddenLayers)
  {
    hiddenKeys.UnionWith(hiddenLayers.SelectMany(layer => layer.WithDescendants()).Select(box => box.Key));
  }

  // What's in a region, with the hidden onion layers that still take up room in it.
  private static IReadOnlyList<MapBoxViewModel> ChildrenOf(MapBoxViewModel region)
  {
    return region.HiddenLayers.Count == 0 ? region.Children : region.Children.Concat(region.HiddenLayers).ToList();
  }

  // Notes the regions among some side-by-side boxes, and the one in each hollow one's middle, by the
  // hollow one's key. The hollow one holds it.
  private void NoteMiddles(IReadOnlyList<MapBoxViewModel> boxes)
  {
    Dictionary<ItemId, MapBoxViewModel> sideBySide = boxes.Where(box => box.IsRegion).ToDictionary(box => box.RegionId!);
    foreach (MapBoxViewModel region in sideBySide.Values)
    {
      regions[region.Key] = region;
      if (region.RegionLook!.MiddleRegionId is ItemId middleId && sideBySide.TryGetValue(middleId, out MapBoxViewModel? middle))
      {
        middles[region.Key] = middle;
        heldKeys.Add(middle.Key);
      }
    }
  }

  // Notes how big each hollow region is while everything in its middle is open. One with no saved size
  // keeps that size while a region in its middle is closed.
  private void NoteSizesWhenOpen()
  {
    foreach ((string key, RegionOutline outline) in measured.Values.SelectMany(region => region.Placements.Outlines))
    {
      if (middles.ContainsKey(key) && regions[key].IsExpanded && !HasClosedMiddle(key))
      {
        sizesWhenOpen[key] = outline.Size;
      }
    }
  }

  private bool HasClosedMiddle(string key)
  {
    return middles.TryGetValue(key, out MapBoxViewModel? middle) && (!middle.IsExpanded || HasClosedMiddle(middle.Key));
  }

  private Size? SizeWhenOpen(string key)
  {
    return HasClosedMiddle(key) && sizesWhenOpen.TryGetValue(key, out Size size) ? size : null;
  }

  // Whether one trial only turns a region further than the one before did.
  private static bool IsOnlyTurned(string key, RegionTrial? before, RegionTrial? next)
  {
    bool isOnlyThisRegion = KeysOf(before).Concat(KeysOf(next)).All(changed => changed == key);
    if (!isOnlyThisRegion || before is null || next is null)
    {
      return false;
    }

    RegionArrangementDto arrangement = next.Arrangements[key];

    return before.Arrangements[key] with { Rotation = arrangement.Rotation } == arrangement;
  }

  private static IEnumerable<string> KeysOf(RegionTrial? trial) => trial?.Keys ?? Array.Empty<string>();

  // The regions among some side-by-side boxes, each with what's in it. One that's in another's
  // middle comes with that one.
  private IReadOnlyList<RegionToPlace> ToPlace(IReadOnlyList<MapBoxViewModel> boxes)
  {
    return boxes
      .Where(box => box.IsRegion && OuterOf(box.Key) is null)
      .Select(ToPlace)
      .ToList();
  }

  private RegionToPlace ToPlace(MapBoxViewModel region)
  {
    RegionLookDto look = region.RegionLook!;
    RegionArrangementDto arrangement = trial?.Arrangements.GetValueOrDefault(region.Key) ?? look.Arrangement;
    IReadOnlyList<MapBoxViewModel> children = ChildrenOf(region);
    List<LayoutBox> boxes = children
      .Where(child => !child.IsRegion)
      .Select(child => new LayoutBox(child.Key, nestedLayout.SizeOf(child)))
      .ToList();
    List<MapBoxViewModel> subRegions = children
      .Where(child => child.RegionLook?.SubRegionOrder is not null)
      .OrderBy(child => TriedPlaceOf(child.Key))
      .ThenBy(child => child.RegionLook!.SubRegionOrder)
      .ToList();
    List<MapBoxViewModel> freeRegions = children.Where(child => child.IsRegion).Except(subRegions).ToList();
    Size? middleSize = SizeOf(arrangement.MiddleWidth, arrangement.MiddleHeight);
    RegionToPlace? middle = middles.TryGetValue(region.Key, out MapBoxViewModel? inside) ? ToPlace(inside) with { Size = middleSize ?? SizeWhenOpen(inside.Key) } : null;

    return new RegionToPlace(
      region.Key,
      look.Shape ?? RegionShape.Rectangle,
      nameSizeOf(region),
      look.IsHollow,
      SizeOf(arrangement.Width, arrangement.Height) ?? SizeWhenOpen(region.Key),
      middleSize,
      OffsetOf(arrangement),
      arrangement.Rotation ?? 0,
      arrangement.Share,
      boxes,
      ToPlace(freeRegions),
      ToPlace(subRegions),
      middle,
      !region.IsExpanded);
  }

  // Its place in the order being tried; the same for all when none is.
  private int TriedPlaceOf(string key) => trial?.Order?.ToList().IndexOf(key) ?? 0;

  private static Size? SizeOf(double? width, double? height)
  {
    return width is null || height is null ? null : new Size(width.Value, height.Value);
  }

  private static Point? OffsetOf(RegionArrangementDto arrangement)
  {
    return arrangement.X is null || arrangement.Y is null ? null : new Point(arrangement.X.Value, arrangement.Y.Value);
  }

  private static Rect BoundsOf(RegionOutline outline)
  {
    List<Point> edge = outline.Edges().SelectMany(loop => loop).ToList();
    Point topLeft = new Point(edge.Min(spot => spot.X), edge.Min(spot => spot.Y));
    Point bottomRight = new Point(edge.Max(spot => spot.X), edge.Max(spot => spot.Y));

    return new Rect(topLeft, bottomRight);
  }

  // A region laid out with its center at (0, 0), and the room it takes up.
  private sealed record MeasuredRegion(RegionToPlace Region, RegionPlacements Placements, Rect Bounds)
  {
    public static MeasuredRegion Of(RegionToPlace region)
    {
      return From(region, RegionLayout.PlaceContents(region, new Point(0, 0)));
    }

    /// <summary>The same region at another angle. It's laid out again only when that changes the room something needs.</summary>
    public MeasuredRegion TurnedTo(RegionToPlace region)
    {
      return RegionLayout.NeedSameRoom(Region, region)
        ? From(region, Placements.TurnedBy(region.Rotation - Region.Rotation))
        : Of(region);
    }

    private static MeasuredRegion From(RegionToPlace region, RegionPlacements placements)
    {
      return new MeasuredRegion(region, placements, BoundsOf(placements.Outlines[region.Key]));
    }
  }
}
