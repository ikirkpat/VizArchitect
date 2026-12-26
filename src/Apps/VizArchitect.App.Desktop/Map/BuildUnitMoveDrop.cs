using Avalonia;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Works out what a drag of build units' boxes on a component's level means where the pointer is:
/// on a component's box (the smallest one under the pointer) they move into that component; on
/// empty space they move into the component being viewed. Anywhere else (another box, a folded
/// box's label line), when a dragged box isn't a build unit, or when every build unit is already
/// in the component, the drag only moves boxes.
/// </summary>
public static class BuildUnitMoveDrop
{
  /// <summary>
  /// The ID of the component the dragged build units move into, or null when the drag moves nothing.
  /// </summary>
  /// <param name="dragged">The boxes dragged.</param>
  /// <param name="buildUnits">The build units the dragged boxes stand for; null when one isn't a build unit.</param>
  /// <param name="point">Where the pointer is, in map units.</param>
  /// <param name="placements">Where every box sits.</param>
  /// <param name="boxes">Every box on the level.</param>
  /// <param name="viewedComponentId">The component whose level is shown.</param>
  public static ItemId? TargetOf(
    IReadOnlyList<MapBoxViewModel> dragged,
    IReadOnlyList<BuildUnitRef>? buildUnits,
    Point point,
    BoxPlacements placements,
    IReadOnlyList<MapBoxViewModel> boxes,
    ItemId viewedComponentId)
  {
    if (buildUnits is null || buildUnits.Count == 0)
    {
      return null;
    }

    ItemId? target = ComponentAt(dragged, point, placements, boxes, viewedComponentId);
    if (target is not ItemId componentId || buildUnits.All(buildUnit => buildUnit.ComponentId == componentId))
    {
      return null;
    }

    return componentId;
  }

  // The component under the point: the smallest box there when it's a component's, the viewed
  // component when there's no box there (or only a region), and none when another box is there.
  private static ItemId? ComponentAt(
    IReadOnlyList<MapBoxViewModel> dragged,
    Point point,
    BoxPlacements placements,
    IReadOnlyList<MapBoxViewModel> boxes,
    ItemId viewedComponentId)
  {
    HashSet<string> draggedAndInside = dragged.SelectMany(box => box.WithDescendants()).Select(box => box.Key).ToHashSet();
    MapBoxViewModel? under = boxes
      .SelectMany(box => box.WithDescendants())
      .Where(box => !box.IsRegion && !draggedAndInside.Contains(box.Key))
      .Where(box => placements.All.TryGetValue(box.Key, out Rect spot) && spot.Contains(point))
      .OrderBy(box => placements.All[box.Key].Width * placements.All[box.Key].Height)
      .FirstOrDefault();

    if (under is null)
    {
      return viewedComponentId;
    }

    if (placements.IsLabelLine(under.Key) || under.Node is not CodeBoxRef node || node.Key is not null)
    {
      return null;
    }

    return node.Owner.ComponentId;
  }
}
