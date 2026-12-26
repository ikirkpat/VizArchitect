using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Works out what a drag of boxes means for regions where the pointer is: over another region (the
/// innermost there) they go in it, and outside the region that holds them they leave it. A hollow
/// region's middle is outside it, and takes one region when it's empty. A sub-region dragged inside the
/// region it divides gets a new place among the others. A box shown inside a placed one counts as in
/// that one's region.
/// </summary>
public static class RegionDrop
{
  /// <summary>
  /// Where the dragged boxes would go, or null when the drag changes no region.
  /// </summary>
  /// <param name="dragged">The boxes dragged.</param>
  /// <param name="point">Where the pointer is, in map units.</param>
  /// <param name="placements">Where every box sits.</param>
  /// <param name="boxes">Every box on the level.</param>
  public static RegionDropTarget? TargetOf(
    IReadOnlyList<MapBoxViewModel> dragged,
    Point point,
    BoxPlacements placements,
    IReadOnlyList<MapBoxViewModel> boxes)
  {
    if (dragged.Count == 0)
    {
      return null;
    }

    MapBoxViewModel? onlyRegion = dragged.Count == 1 && dragged[0].IsRegion ? dragged[0] : null;
    MapBoxViewModel? divided = onlyRegion?.RegionLook!.SubRegionOrder is null ? null : RegionAround(onlyRegion, boxes);
    if (divided is not null && placements.Regions.SettledOutlines[divided.Key].Contains(point))
    {
      return NewPlaceOf(onlyRegion!, divided, point, placements.Regions.SettledOutlines);
    }

    HashSet<string> draggedAlong = dragged.SelectMany(box => KeysMovedWith(box, placements)).ToHashSet();
    RegionDropTarget? under = PlacesUnder(point, placements.Regions, boxes, draggedAlong)
      .FirstOrDefault(place => place.Place != RegionDropPlace.Middle || onlyRegion is not null);
    if (under is null)
    {
      return dragged.Any(box => IsHeldByARegion(box, boxes, placements)) ? new RegionDropTarget(null) : null;
    }

    bool areAllThere = under.Place == RegionDropPlace.Middle
      ? placements.Regions.OuterOf(onlyRegion!.Key) == under.RegionKey
      : dragged.All(box => placements.Regions.OuterOf(box.Key) is null && RegionAround(box, boxes)?.Key == under.RegionKey);
    return areAllThere ? null : under;
  }

  /// <summary>
  /// The innermost region, or empty middle of one, at a point; null for none.
  /// </summary>
  /// <param name="point">The point, in map units.</param>
  /// <param name="placements">Where every box sits.</param>
  /// <param name="boxes">Every box on the level.</param>
  public static RegionDropTarget? InnermostAt(Point point, BoxPlacements placements, IReadOnlyList<MapBoxViewModel> boxes)
  {
    return PlacesUnder(point, placements.Regions, boxes, new HashSet<string>()).FirstOrDefault();
  }

  /// <summary>
  /// The key of the hollow region whose empty middle is at a point, or null when there's none, or a region
  /// in that middle's space is there instead.
  /// </summary>
  /// <param name="point">The point, in map units.</param>
  /// <param name="placements">Where every box sits.</param>
  /// <param name="boxes">Every box on the level.</param>
  public static string? EmptyMiddleAt(Point point, BoxPlacements placements, IReadOnlyList<MapBoxViewModel> boxes)
  {
    RegionDropTarget? innermost = InnermostAt(point, placements, boxes);
    return innermost?.Place == RegionDropPlace.Middle ? innermost.RegionKey : null;
  }

  // The regions, and the middles with nothing in them, under a point, innermost first. The middle of a
  // region that's dragged away counts as empty.
  private static IEnumerable<RegionDropTarget> PlacesUnder(
    Point point,
    RegionSpots regions,
    IReadOnlyList<MapBoxViewModel> boxes,
    HashSet<string> exceptKeys)
  {
    List<(RegionDropTarget Target, double Area)> places = new List<(RegionDropTarget Target, double Area)>();
    foreach (MapBoxViewModel region in boxes.SelectMany(box => box.WithDescendants()).Where(box => box.IsRegion && !exceptKeys.Contains(box.Key)))
    {
      if (!regions.SettledOutlines.TryGetValue(region.Key, out RegionOutline? outline))
      {
        continue;
      }

      if (outline.Contains(point))
      {
        places.Add((new RegionDropTarget(region.Key), outline.AreaWithMiddle));
      }

      bool isMiddleFree = region.RegionLook!.MiddleRegionId is null || (regions.MiddleOf(region.Key) is string middleKey && exceptKeys.Contains(middleKey));
      if (isMiddleFree && outline.MiddleOutline is RegionOutline middle && middle.Contains(point))
      {
        places.Add((new RegionDropTarget(region.Key, RegionDropPlace.Middle), middle.AreaWithMiddle));
      }
    }

    return places.OrderBy(place => place.Area).Select(place => place.Target);
  }

  // Where a sub-region would go among the others: before or after the one under the pointer, by which half
  // of it the pointer is in, or last over free space. Null when that's where it is.
  private static RegionDropTarget? NewPlaceOf(
    MapBoxViewModel dragged,
    MapBoxViewModel divided,
    Point point,
    IReadOnlyDictionary<string, RegionOutline> outlines)
  {
    List<string> order = divided.Children
      .Where(child => child.RegionLook?.SubRegionOrder is not null)
      .OrderBy(child => child.RegionLook!.SubRegionOrder)
      .Select(child => child.Key)
      .ToList();
    string? under = order.Find(key => outlines[key].Contains(point));
    if (under == dragged.Key)
    {
      return null;
    }

    int current = order.IndexOf(dragged.Key);
    string? currentAfter = current == 0 ? null : order[current - 1];
    order.RemoveAt(current);
    int next = order.Count;
    if (under is not null)
    {
      bool isPastHalf = IsPastHalf(outlines[under], point, outlines[divided.Key].IsSolidRectangle);
      next = order.IndexOf(under) + (isPastHalf ? 1 : 0);
    }

    string? after = next == 0 ? null : order[next - 1];
    return after == currentAfter ? null : new RegionDropTarget(divided.Key, RegionDropPlace.Order, after);
  }

  private static bool IsPastHalf(RegionOutline part, Point point, bool isInLines)
  {
    return isInLines ? part.PartsBefore(point).X > 0.5 : part.AreaBefore(point) > part.Area / 2;
  }

  private static IEnumerable<string> KeysMovedWith(MapBoxViewModel box, BoxPlacements placements)
  {
    return box.IsRegion ? placements.Regions.KeysMovedWith(box.Key) : box.WithDescendants().Select(inside => inside.Key);
  }

  // The innermost region around a box, however deep the box is in it.
  private static MapBoxViewModel? RegionAround(MapBoxViewModel box, IReadOnlyList<MapBoxViewModel> boxes)
  {
    return boxes
      .SelectMany(candidate => candidate.WithDescendants())
      .LastOrDefault(candidate => candidate.IsRegion && candidate.WithDescendants().Skip(1).Any(inside => inside.Key == box.Key));
  }

  private static bool IsHeldByARegion(MapBoxViewModel box, IReadOnlyList<MapBoxViewModel> boxes, BoxPlacements placements)
  {
    return placements.Regions.OuterOf(box.Key) is not null || boxes
      .SelectMany(candidate => candidate.WithDescendants())
      .Any(candidate => candidate.IsRegion && candidate.Children.Any(child => child.Key == box.Key));
  }
}
