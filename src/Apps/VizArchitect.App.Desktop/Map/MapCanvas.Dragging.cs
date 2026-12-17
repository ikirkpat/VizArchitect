using Avalonia;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The box-moving part of the map. Dragging a box moves it, and dragging one of several selected
/// boxes moves every shown selected box. A package inside a group's box moves freely, so it can be
/// dragged out of the group. On release, packages dropped on a group's box join that group, and
/// packages dropped outside the group they were in leave it; under a plan, code items dropped on
/// another code box move into it (<see cref="CodeMoveDrop"/>), and that box is outlined in blue
/// while they're dragged over it. On a component's level, build units inside a component's box move
/// freely too, and build units dropped on another component's box, or on empty space, move into that
/// component, or the one viewed (<see cref="BuildUnitMoveDrop"/>); the component is outlined in blue
/// (a frame inside the map's edge for the one viewed), or in the not-allowed look when Core would
/// refuse. Any other drag only moves boxes.
/// </summary>
public sealed partial class MapCanvas
{
  private List<string> draggedKeys = new List<string>();
  private HashSet<string> freeDraggedKeys = new HashSet<string>();
  private Vector appliedDragDistance;
  private bool isPastDragThreshold;
  private string? dropTargetKey;
  private ItemId? buildUnitDropComponentId;

  private const double ViewedComponentDropFrameThickness = 3;

  // Starts moving the pressed box, or every shown selected box when it's one of them.
  private void StartMovingBoxes(MapBoxViewModel pressedBox)
  {
    List<string> keys = DragKeysFor(pressedBox).Where(current.Placements.CanMove).ToList();
    if (keys.Count == 0)
    {
      return;
    }

    drag = PointerDrag.MovingBox;
    draggedKeys = keys;
    freeDraggedKeys = GroupedPackageKeys(keys);
    freeDraggedKeys.UnionWith(BuildUnitsInComponentBoxKeys(keys));
    appliedDragDistance = default;
    isPastDragThreshold = false;
  }

  private IReadOnlyList<string> DragKeysFor(MapBoxViewModel pressedBox)
  {
    List<string> selectedKeys = Level?.Selection.ShownBoxes().Select(box => box.Key).ToList() ?? new List<string>();
    return selectedKeys.Contains(pressedBox.Key) ? selectedKeys : new[] { pressedBox.Key };
  }

  // The dragged packages shown inside a group's box that isn't dragged too: they move freely.
  private HashSet<string> GroupedPackageKeys(List<string> keys)
  {
    return AllCurrentBoxes()
      .Where(box => box.IsPackageGroup && !keys.Contains(box.Key))
      .SelectMany(group => group.Children)
      .Where(child => child.PackageName is not null && keys.Contains(child.Key))
      .Select(child => child.Key)
      .ToHashSet();
  }

  // The dragged build units shown inside a component's box on a component's level: they move
  // freely, so they can be dragged out of it.
  private IEnumerable<string> BuildUnitsInComponentBoxKeys(List<string> keys)
  {
    if (Level is not ComponentLevelViewModel)
    {
      return Array.Empty<string>();
    }

    return AllCurrentBoxes()
      .Where(box => box.Node is CodeBoxRef node && node.Key is null && node.Owner.ComponentId is not null && !keys.Contains(box.Key))
      .SelectMany(component => component.Children)
      .Where(child => child.Node is CodeBoxRef node && node.Key is null && node.Owner.BuildUnit is not null && keys.Contains(child.Key))
      .Select(child => child.Key);
  }

  private void MoveDraggedBoxes(Point pointerPosition)
  {
    Vector screenDistance = pointerPosition - dragStartPosition;
    if (!isPastDragThreshold && !IsPastDragThreshold(screenDistance))
    {
      return;
    }

    if (!isPastDragThreshold)
    {
      StartBuildUnitDrag();
    }

    isPastDragThreshold = true;
    Vector mapDistance = screenDistance / Viewport.Zoom;
    Vector step = mapDistance - appliedDragDistance;
    appliedDragDistance = mapDistance;
    current.Placements.MoveAll(draggedKeys.Where(key => !freeDraggedKeys.Contains(key)).ToList(), step);
    current.Placements.DragFree(freeDraggedKeys, step);
    Point mapPoint = Viewport.ToMapPoint(pointerPosition);
    dropTargetKey = CodeDropTargetAt(mapPoint);
    buildUnitDropComponentId = BuildUnitDropTargetAt(mapPoint);
    InvalidateVisual();
  }

  // Whether the box is the component box the dragged build units would move into.
  private bool IsBuildUnitDropTarget(MapBoxViewModel? box)
  {
    if (buildUnitDropComponentId is not ItemId componentId || box?.Node is not CodeBoxRef node || node.Key is not null)
    {
      return false;
    }

    return node.Owner.ComponentId == componentId;
  }

  // Outlined in blue, or in the not-allowed look when Core would refuse the move.
  private BoxLook BuildUnitDropLook()
  {
    bool isRefused = Level is ComponentLevelViewModel componentLevel
      && buildUnitDropComponentId is ItemId componentId
      && componentLevel.MoveVerdictFor(componentId) == BuildUnitMoveVerdict.Refused;

    return isRefused ? BoxLook.NotAllowed : BoxLook.DropTarget;
  }

  // While dragged build units would move into the component viewed, a frame inside the map's edge
  // says so, in the same look a component's box would take.
  private void DrawViewedComponentDropFrame(DrawingContext context)
  {
    if (Level is not ComponentLevelViewModel componentLevel || buildUnitDropComponentId != componentLevel.ComponentId)
    {
      return;
    }

    Pen pen = new Pen(BorderOf(BuildUnitDropLook()), ViewedComponentDropFrameThickness);
    Rect frame = new Rect(Bounds.Size).Deflate(ViewedComponentDropFrameThickness);
    context.DrawRectangle(null, pen, frame);
  }

  // Asks the level, aside, where the dragged build units may go, and redraws once it knows.
  private async void StartBuildUnitDrag()
  {
    if (Level is not ComponentLevelViewModel componentLevel || componentLevel.IsReadOnly)
    {
      return;
    }

    await componentLevel.StartBuildUnitDrag(draggedKeys);
    InvalidateVisual();
  }

  // The component the dragged build units would move into if they were dropped at the point; null
  // when the level doesn't move build units on a drop, or the drop would only move boxes.
  private ItemId? BuildUnitDropTargetAt(Point mapPoint)
  {
    if (Level is not ComponentLevelViewModel componentLevel || componentLevel.IsReadOnly)
    {
      return null;
    }

    List<MapBoxViewModel> dragged = draggedKeys.Select(BoxWithKey).OfType<MapBoxViewModel>().ToList();
    IReadOnlyList<BuildUnitRef>? buildUnits = componentLevel.BuildUnitsOf(dragged);

    return BuildUnitMoveDrop.TargetOf(
      dragged,
      buildUnits,
      mapPoint,
      current.Placements,
      componentLevel.Boxes,
      componentLevel.ComponentId);
  }

  // The code box the dragged item would move into if it were dropped at the point, outlined in
  // blue while it's dragged; null when the level doesn't move code on a drop.
  private string? CodeDropTargetAt(Point mapPoint)
  {
    if (Level is null || Level.IsReadOnly || !Level.MovesCodeOnDrop)
    {
      return null;
    }

    List<MapBoxViewModel> dragged = draggedKeys.Select(BoxWithKey).OfType<MapBoxViewModel>().ToList();
    return CodeMoveDrop.TargetOf(dragged, mapPoint, current.Placements, Level.Boxes);
  }

  // A click selects only the box pressed; a drag of packages may change their group.
  private async void FinishMovingBoxes(Point releasePoint)
  {
    dropTargetKey = null;
    if (!isPastDragThreshold)
    {
      SelectOnlyClickedBox();
      return;
    }

    List<MapBoxViewModel> dragged = draggedKeys.Select(BoxWithKey).OfType<MapBoxViewModel>().ToList();
    ItemId? buildUnitTarget = BuildUnitDropTargetAt(releasePoint);
    buildUnitDropComponentId = null;
    if (buildUnitTarget is ItemId componentId)
    {
      await DropBuildUnits(componentId);
      return;
    }

    if (Level is ComponentLevelViewModel draggingLevel)
    {
      draggingLevel.EndBuildUnitDrag();
    }

    PackageDropTarget? target = Level is null || Level.IsReadOnly ? null : PackageDrop.TargetOf(dragged, releasePoint, current.Placements, Level.Boxes);
    if (target is null)
    {
      SettleFreeBoxes();
      InvalidateVisual();
      await DropCodeItem(dragged, releasePoint);
      return;
    }

    if (target.GroupKey is null && draggedKeys.Count > 0)
    {
      current.Placements.PlaceNextNewAt(current.Placements.All[draggedKeys[0]].TopLeft);
    }

    await Level!.DropPackages(draggedKeys, target.GroupKey);
  }

  // Build units dropped on a component move into it. One dropped on the viewed component's space
  // takes its spot there; if the move is refused, boxes dragged out of a component's box go back.
  private async Task DropBuildUnits(ItemId componentId)
  {
    ComponentLevelViewModel componentLevel = (ComponentLevelViewModel)Level!;
    List<string> keys = draggedKeys.ToList();
    if (componentId == componentLevel.ComponentId && keys.Count > 0)
    {
      current.Placements.PlaceNextNewAt(current.Placements.All[keys[0]].TopLeft);
    }

    await componentLevel.DropBuildUnits(keys, componentId);
    if (keys.Any(key => BoxWithKey(key) is not null))
    {
      SettleFreeBoxes();
    }

    InvalidateVisual();
  }

  // Code items dropped on another code box move into it, when the level moves code on a drop.
  private async Task DropCodeItem(List<MapBoxViewModel> dragged, Point releasePoint)
  {
    if (Level is null || Level.IsReadOnly)
    {
      return;
    }

    if (CodeMoveDrop.TargetOf(dragged, releasePoint, current.Placements, Level.Boxes) is string targetKey)
    {
      await Level.DropCodeItems(dragged.Select(box => box.Key).ToList(), targetKey);
    }
  }

  private void SelectOnlyClickedBox()
  {
    if (soloSelectOnClickKey is not null && BoxWithKey(soloSelectOnClickKey) is MapBoxViewModel clicked)
    {
      Level?.Selection.Replace(clicked);
    }

    soloSelectOnClickKey = null;
  }

  // Packages dragged free that stay in their group go back inside its box, as near as they can.
  private void SettleFreeBoxes()
  {
    Dictionary<string, Point> droppedAt = freeDraggedKeys
      .Where(current.Placements.All.ContainsKey)
      .ToDictionary(key => key, key => current.Placements.All[key].TopLeft);
    current.Placements.ForgetFreeSpots();
    foreach (KeyValuePair<string, Point> spot in droppedAt)
    {
      current.Placements.Move(spot.Key, spot.Value);
    }
  }
}
