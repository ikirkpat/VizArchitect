using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The box-moving part of the map. Dragging a box moves it, and dragging one of several selected
/// boxes moves every shown selected box. A package inside a group's box moves freely, so it can be
/// dragged out of the group. On release, packages dropped on a group's box join that group, and
/// packages dropped outside the group they were in leave it; under a plan, code items dropped on
/// another code box move into it (<see cref="CodeMoveDrop"/>), and that box is outlined in blue
/// while they're dragged over it; any other drag only moves boxes.
/// </summary>
public sealed partial class MapCanvas
{
  private List<string> draggedKeys = new List<string>();
  private HashSet<string> freeDraggedKeys = new HashSet<string>();
  private Vector appliedDragDistance;
  private bool isPastDragThreshold;
  private string? dropTargetKey;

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

  private void MoveDraggedBoxes(Point pointerPosition)
  {
    Vector screenDistance = pointerPosition - dragStartPosition;
    if (!isPastDragThreshold && !IsPastDragThreshold(screenDistance))
    {
      return;
    }

    isPastDragThreshold = true;
    Vector mapDistance = screenDistance / Viewport.Zoom;
    Vector step = mapDistance - appliedDragDistance;
    appliedDragDistance = mapDistance;
    current.Placements.MoveAll(draggedKeys.Where(key => !freeDraggedKeys.Contains(key)).ToList(), step);
    current.Placements.DragFree(freeDraggedKeys, step);
    dropTargetKey = CodeDropTargetAt(Viewport.ToMapPoint(pointerPosition));
    InvalidateVisual();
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
