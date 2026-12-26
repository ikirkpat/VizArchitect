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
/// refuse. Boxes dropped on a region go in it, unless they're dropped on a box in it that takes them;
/// the region is outlined the same way. Boxes dropped outside their region leave it, unless the drop
/// means something else (<see cref="RegionDrop"/>). A region dragged takes everything in it along, and
/// its new position is saved on release. Any other drag only moves boxes.
/// </summary>
public sealed partial class MapCanvas
{
  private List<string> draggedKeys = new List<string>();
  private HashSet<string> freeDraggedKeys = new HashSet<string>();
  private Vector appliedDragDistance;
  private bool isPastDragThreshold;
  private string? dropTargetKey;
  private ItemId? buildUnitDropComponentId;
  private List<string> draggedRegionKeys = new List<string>();
  private RegionDropTarget? regionDrop;

  private const double ViewedComponentDropFrameThickness = 3;

  // Starts moving the pressed box, or every shown selected box when it's one of them.
  private void StartMovingBoxes(MapBoxViewModel pressedBox)
  {
    List<string> keys = DragKeysFor(pressedBox).Where(CanDrag).ToList();
    HashSet<string> draggedAlong = keys.Where(IsRegion).SelectMany(key => current.Placements.Regions.KeysMovedWith(key).Skip(1)).ToHashSet();
    keys.RemoveAll(draggedAlong.Contains);
    if (keys.Count == 0)
    {
      return;
    }

    drag = PointerDrag.MovingBox;
    draggedKeys = keys;
    draggedRegionKeys = keys.Where(key => IsRegion(key) && current.Placements.Regions.Holds(key)).ToList();
    freeDraggedKeys = GroupedPackageKeys(keys);
    freeDraggedKeys.UnionWith(BuildUnitsInComponentBoxKeys(keys));
    freeDraggedKeys.UnionWith(NodesInRegionKeys(keys));
    appliedDragDistance = default;
    isPastDragThreshold = false;
  }

  // Where a region is gets saved, so it stays put while the app can't edit.
  private bool CanDrag(string key) => current.Placements.CanMove(key) && !(IsRegion(key) && Level?.IsReadOnly == true);

  private bool IsRegion(string key) => current.Placements.Regions.Outlines.ContainsKey(key);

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

  // The dragged nodes a region holds, when it isn't dragged too: they move freely, so they can be
  // dragged out of it.
  private IEnumerable<string> NodesInRegionKeys(List<string> keys)
  {
    return AllCurrentBoxes()
      .Where(box => box.IsRegion && !keys.Contains(box.Key))
      .SelectMany(region => region.Children)
      .Where(child => !child.IsRegion && keys.Contains(child.Key))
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
      StartRegionDrag();
    }

    isPastDragThreshold = true;
    Vector mapDistance = screenDistance / Viewport.Zoom;
    Vector step = mapDistance - appliedDragDistance;
    appliedDragDistance = mapDistance;
    current.Placements.MoveAll(KeysMovedOnTheMap(), step);
    current.Placements.DragFree(freeDraggedKeys, step);
    if (draggedRegionKeys.Count > 0)
    {
      current.Placements.DragRegions(draggedRegionKeys, mapDistance);
    }

    Point mapPoint = Viewport.ToMapPoint(pointerPosition);
    dropTargetKey = CodeDropTargetAt(mapPoint);
    buildUnitDropComponentId = BuildUnitDropTargetAt(mapPoint);
    regionDrop = RegionDropTargetAt(mapPoint);
    if (regionDrop?.RegionKey is not null)
    {
      buildUnitDropComponentId = null;
    }

    MakeRoomFor(regionDrop);
    InvalidateVisual();
  }

  // The dragged boxes that aren't dragged out of anything.
  private List<string> KeysMovedOnTheMap()
  {
    return draggedKeys.Where(key => !freeDraggedKeys.Contains(key) && !draggedRegionKeys.Contains(key)).ToList();
  }

  // While a sub-region is dragged to a new place among the others, they show the order it would give.
  private void MakeRoomFor(RegionDropTarget? target)
  {
    BoxPlacements placements = current.Placements;
    if (target?.Place != RegionDropPlace.Order)
    {
      if (placements.Regions.IsTrying)
      {
        placements.TryRegions(null);
      }

      return;
    }

    string draggedKey = draggedKeys[0];
    List<string> order = placements.Regions.NeedsOf(target.RegionKey!)!.Keys.Where(key => key != draggedKey).ToList();
    int place = target.AfterKey is null ? 0 : order.IndexOf(target.AfterKey) + 1;
    order.Insert(place, draggedKey);
    placements.TryRegions(new RegionTrial(new Dictionary<string, RegionArrangementDto>(), order));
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

  // Asks the level, aside, which regions the dragged boxes may go in, and redraws once it knows.
  private async void StartRegionDrag()
  {
    if (Level is null || Level.IsReadOnly)
    {
      return;
    }

    await Level.StartRegionDrag(draggedKeys);
    InvalidateVisual();
  }

  // The region the dragged boxes would go in, or leave, if they were dropped at the point; null when
  // the level holds no regions, or a box in the region takes them instead.
  private RegionDropTarget? RegionDropTargetAt(Point mapPoint)
  {
    if (Level is null || Level.IsReadOnly || Level.ScopeRef is null)
    {
      return null;
    }

    List<MapBoxViewModel> dragged = draggedKeys.Select(BoxWithKey).OfType<MapBoxViewModel>().ToList();
    RegionDropTarget? target = RegionDrop.TargetOf(dragged, mapPoint, current.Placements, Level.Boxes);
    return target?.RegionKey is not null && IsTakenByABoxAt(mapPoint, dragged) ? null : target;
  }

  // Whether a component, package group or code box under the point takes the dragged boxes.
  private bool IsTakenByABoxAt(Point mapPoint, List<MapBoxViewModel> dragged)
  {
    ItemId? viewedComponentId = (Level as ComponentLevelViewModel)?.ComponentId;
    ItemId? componentId = BuildUnitDropTargetAt(mapPoint);
    bool isOnAComponent = componentId is not null && componentId != viewedComponentId;

    return isOnAComponent
      || CodeDropTargetAt(mapPoint) is not null
      || PackageDrop.TargetOf(dragged, mapPoint, current.Placements, Level!.Boxes)?.GroupKey is not null;
  }

  private BoxLook RegionDropLook(string regionKey) => Level?.IsRegionRefused(regionKey) == true ? BoxLook.NotAllowed : BoxLook.DropTarget;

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

  // A click selects only the box pressed; a drag may put boxes in something, or take them out of it.
  private async void FinishMovingBoxes(Point releasePoint)
  {
    dropTargetKey = null;
    regionDrop = null;
    if (!isPastDragThreshold)
    {
      SelectOnlyClickedBox();
      return;
    }

    List<MapBoxViewModel> dragged = draggedKeys.Select(BoxWithKey).OfType<MapBoxViewModel>().ToList();
    ItemId? buildUnitTarget = BuildUnitDropTargetAt(releasePoint);
    RegionDropTarget? regionTarget = RegionDropTargetAt(releasePoint);
    buildUnitDropComponentId = null;
    if (regionTarget?.RegionKey is not null)
    {
      EndDragChecks();
      await DropInRegion(regionTarget);
      return;
    }

    if (buildUnitTarget is ItemId componentId)
    {
      await DropBuildUnits(componentId);
      return;
    }

    EndDragChecks();
    PackageDropTarget? target = Level is null || Level.IsReadOnly ? null : PackageDrop.TargetOf(dragged, releasePoint, current.Placements, Level.Boxes);
    if (target is null && regionTarget is not null && CodeDropTargetAt(releasePoint) is null)
    {
      await DropInRegion(regionTarget);
      return;
    }

    if (target is null)
    {
      IReadOnlyList<RegionPlaceDto> places = PlacesWhereDropped(dragged);
      if (places.Count > 0)
      {
        await ArrangeDraggedRegions(places);
        return;
      }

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

  private void EndDragChecks()
  {
    (Level as ComponentLevelViewModel)?.EndBuildUnitDrag();
    Level?.EndRegionDrag();
  }

  // Boxes dropped on a region go in it, and boxes dropped outside theirs leave it. If the move is
  // refused or canceled, they go back where they were.
  private async Task DropInRegion(RegionDropTarget target)
  {
    List<string> keys = draggedKeys.ToList();
    List<string> movedKeys = KeysMovedOnTheMap();
    Vector distance = appliedDragDistance;
    BoxPlacements placements = current.Placements;
    string? firstNodeKey = keys.Find(key => !IsRegion(key));
    if (target.RegionKey is null && firstNodeKey is not null)
    {
      placements.PlaceNextNewAt(placements.All[firstNodeKey].TopLeft);
    }

    bool isMoved = target.Place switch
    {
      RegionDropPlace.Middle => await Level!.DropInMiddle(keys[0], target.RegionKey!),
      RegionDropPlace.Order => await Level!.MoveSubRegion(keys[0], target.AfterKey),
      _ => await Level!.DropInRegion(keys, target.RegionKey, PlacesDroppedIn(target.RegionKey, keys)),
    };
    if (!isMoved)
    {
      placements.ForgetRightClickSpot();
      placements.ForgetFreeSpots();
      placements.MoveAll(movedKeys, -distance);
    }

    InvalidateVisual();
  }

  // Where the dragged regions go in the region they're dropped on, or on the map.
  private List<RegionPlaceDto> PlacesDroppedIn(string? regionKey, List<string> keys)
  {
    RegionSpots regions = current.Placements.Regions;
    RegionOutline? around = regionKey is null ? null : regions.SettledOutlines[regionKey];
    return keys.Select(BoxWithKey)
      .OfType<MapBoxViewModel>()
      .Where(box => box.IsRegion)
      .Select(region => RegionPlaces.DroppedAt(
        region,
        regions.Outlines[region.Key],
        current.Placements.All[region.Key],
        around,
        regions.OuterOf(region.Key) is not null))
      .ToList();
  }

  // Where dragged regions are now in what they were already in. A sub-region stays fitted, and an inner
  // layer stays in its middle.
  private List<RegionPlaceDto> PlacesWhereDropped(List<MapBoxViewModel> dragged)
  {
    RegionSpots regions = current.Placements.Regions;
    List<RegionPlaceDto> places = new List<RegionPlaceDto>();
    foreach (MapBoxViewModel region in dragged.Where(box => box.IsRegion && box.RegionLook!.SubRegionOrder is null && regions.OuterOf(box.Key) is null))
    {
      MapBoxViewModel? parent = AllCurrentBoxes().FirstOrDefault(box => box.Children.Any(child => child.Key == region.Key));
      RegionOutline? around = parent is null ? null : regions.SettledOutlines[parent.Key];
      places.Add(RegionPlaces.MovedTo(region, regions.Outlines[region.Key], around));
    }

    return places;
  }

  // Saves where regions were dragged to. If that's refused, everything goes back where it was.
  private async Task ArrangeDraggedRegions(IReadOnlyList<RegionPlaceDto> places)
  {
    List<string> movedKeys = KeysMovedOnTheMap();
    Vector distance = appliedDragDistance;
    BoxPlacements placements = current.Placements;
    bool hasFreeNodes = freeDraggedKeys.Count > 0;
    bool isArranged = await Level!.ArrangeRegions(places);
    if (!isArranged)
    {
      placements.ForgetFreeSpots();
      placements.MoveAll(movedKeys, -distance);
    }
    else if (hasFreeNodes)
    {
      SettleFreeBoxes();
    }

    InvalidateVisual();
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
