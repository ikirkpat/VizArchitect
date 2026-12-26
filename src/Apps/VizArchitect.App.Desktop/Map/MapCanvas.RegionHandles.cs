using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Sizing and turning regions. The one region selected can be dragged by its edges and corners, by the
/// edge of its middle, and by the anchor above it, which turns it. A sub-region has only its borders with
/// the others. Regions are laid out again on screen while they're dragged, and saved once, on release.
/// Two layers of an onion share an edge, so it's the outer one's middle that's sized. While the app can't
/// edit there are no handles.
/// </summary>
public sealed partial class MapCanvas
{
  private const double HandleReach = 6;
  private const double HandleSize = 8;
  private const double AnchorRadius = 6;

  // More of a region than this, compared to before, means it grew to hold a part that got too small.
  private const double GrownShare = 1.0001;

  private static readonly IBrush HandleFill = Brushes.White;
  private static readonly Cursor SizingCursor = new Cursor(StandardCursorType.SizeAll);
  private static readonly Cursor TurningCursor = new Cursor(StandardCursorType.Hand);

  private RegionHandleDrag? handleDrag;
  private RegionTrial? handleTrial;

  // Where a handle was dragged to since it was last laid out; null when that's laid out already.
  private Point? awaitedHandlePosition;
  private bool isLaidOutThisFrame;

  /// <summary>
  /// Where a region's anchor is drawn, in map units, or null when it has none now: only the one region
  /// selected has one, unless it's a sub-region or the app can't edit.
  /// </summary>
  public Point? AnchorSpotOf(string boxKey)
  {
    MapBoxViewModel? region = RegionWithHandles();
    if (region?.Key != boxKey || region.RegionLook!.SubRegionOrder is not null)
    {
      return null;
    }

    return RegionHandles.AnchorOf(current.Placements.Regions.Outlines[boxKey], MapReach);
  }

  // How near the pointer has to be to a handle, in map units, so it's as easy to grab at any zoom.
  private double MapReach => HandleReach / Viewport.Zoom;

  private MapBoxViewModel? RegionWithHandles()
  {
    if (Level is null || Level.IsReadOnly || Level.ScopeRef is null || Level.Selection.SingleBox is not { IsRegion: true } selected)
    {
      return null;
    }

    return RegionOutlineOf(selected.Key) is null ? null : selected;
  }

  // Starts a drag of the handle under the pointer. Returns whether there was one there.
  private bool HandleRegionHandlePress(PointerPressedEventArgs args, Point pressedAt, MapBoxViewModel? pressedBox)
  {
    if (IsTogglePress(args) || RegionHandleAt(pressedAt, pressedBox) is not RegionHandle handle)
    {
      return false;
    }

    handleDrag = DragOf(handle, RegionWithHandles()!, pressedAt);
    handleTrial = null;
    awaitedHandlePosition = null;
    drag = handle.Part == RegionHandlePart.Anchor ? PointerDrag.Rotating : PointerDrag.Resizing;
    isPastDragThreshold = false;
    dragStartPosition = args.GetPosition(this);
    lastPointerPosition = dragStartPosition;
    args.Pointer.Capture(this);
    return true;
  }

  // A node drawn over an edge is what's under the pointer, not the edge.
  private RegionHandle? RegionHandleAt(Point mapPoint, MapBoxViewModel? boxThere)
  {
    if (RegionWithHandles() is not MapBoxViewModel region)
    {
      return null;
    }

    RegionSpots regions = current.Placements.Regions;
    RegionHandle? handle = region.RegionLook!.SubRegionOrder is null
      ? RegionHandles.HandleAt(regions.Outlines[region.Key], mapPoint, MapReach)
      : BorderOfSubRegionAt(region, mapPoint);
    bool isUnderANode = boxThere is { IsRegion: false } && handle?.Part != RegionHandlePart.Anchor;
    return isUnderANode || IsEdgeOfAClosedRegion(handle, region) ? null : handle;
  }

  // A closed region isn't drawn at its saved size, so its edges can't be dragged. It can still be turned.
  private bool IsEdgeOfAClosedRegion(RegionHandle? handle, MapBoxViewModel region)
  {
    return handle?.Part switch
    {
      RegionHandlePart.OuterEdge => !region.IsExpanded,
      RegionHandlePart.InnerEdge => !region.IsExpanded || BoxWithKey(current.Placements.Regions.MiddleOf(region.Key))?.IsExpanded == false,
      _ => false,
    };
  }

  private RegionHandle? BorderOfSubRegionAt(MapBoxViewModel subRegion, Point mapPoint)
  {
    RegionSpots regions = current.Placements.Regions;
    MapBoxViewModel divided = RegionDividedBy(subRegion);
    if (regions.NeedsOf(divided.Key) is not DivisionNeeds needs)
    {
      return null;
    }

    List<RegionOutline> parts = needs.Keys.Select(key => regions.Outlines[key]).ToList();
    int index = needs.Keys.ToList().IndexOf(subRegion.Key);
    RegionOutline outline = regions.Outlines[divided.Key];
    if (RegionHandles.BorderAt(outline, parts, index, mapPoint, MapReach) is not RegionHandle handle)
    {
      return null;
    }

    IReadOnlyList<int> sizedParts = RegionSlicer.PartsSizedAt(outline, parts.Count, handle.Border);
    bool isAnyClosed = sizedParts.Any(place => BoxWithKey(needs.Keys[place])?.IsExpanded == false);
    return isAnyClosed ? null : handle;
  }

  private MapBoxViewModel RegionDividedBy(MapBoxViewModel subRegion)
  {
    return AllCurrentBoxes().First(box => box.Children.Any(child => child.Key == subRegion.Key));
  }

  private RegionHandleDrag DragOf(RegionHandle handle, MapBoxViewModel region, Point from)
  {
    RegionSpots regions = current.Placements.Regions;
    if (handle.Part == RegionHandlePart.Border)
    {
      string dividedKey = RegionDividedBy(region).Key;
      return new RegionHandleDrag(handle, dividedKey, false, regions.Outlines[dividedKey], from, regions.NeedsOf(dividedKey));
    }

    RegionOutline outline = regions.Outlines[region.Key];
    if (handle.Part == RegionHandlePart.InnerEdge)
    {
      return new RegionHandleDrag(handle, region.Key, true, outline.MiddleOutline!, from);
    }

    string? outerKey = regions.OuterOf(region.Key);
    bool isSharedEdge = handle.Part == RegionHandlePart.OuterEdge && outerKey is not null;
    return new RegionHandleDrag(handle, isSharedEdge ? outerKey! : region.Key, isSharedEdge, outline, from);
  }

  // The pointer can move many times a frame, and laying regions out takes a while. So the first move is laid
  // out right away, and the ones after it wait for the next frame.
  private void DragHandle(Point pointerPosition)
  {
    if (!isPastDragThreshold && !IsPastDragThreshold(pointerPosition - dragStartPosition))
    {
      return;
    }

    isPastDragThreshold = true;
    awaitedHandlePosition = pointerPosition;
    if (!isLaidOutThisFrame)
    {
      LayOutHandleDrag();
      isLaidOutThisFrame = true;
      TopLevel.GetTopLevel(this)!.RequestAnimationFrame(_ => StartHandleFrame());
    }
  }

  private void StartHandleFrame()
  {
    isLaidOutThisFrame = false;
    if (awaitedHandlePosition is Point position)
    {
      DragHandle(position);
    }
  }

  private void LayOutHandleDrag()
  {
    if (awaitedHandlePosition is not Point position)
    {
      return;
    }

    awaitedHandlePosition = null;
    Point mapPoint = Viewport.ToMapPoint(position);
    if (handleDrag!.Handle.Part == RegionHandlePart.Border)
    {
      DragBorder(handleDrag, mapPoint);
    }
    else if (BoxWithKey(handleDrag.ChangedKey)?.RegionLook?.Arrangement is RegionArrangementDto saved)
    {
      RegionArrangementDto tried = handleDrag.Handle.Part == RegionHandlePart.Anchor
        ? TurnedToward(handleDrag, saved, mapPoint)
        : SizedTo(handleDrag, saved, mapPoint);
      TryHandle(new RegionTrial(new Dictionary<string, RegionArrangementDto> { [handleDrag.ChangedKey] = tried }));
    }

    InvalidateVisual();
  }

  private void TryHandle(RegionTrial trial)
  {
    handleTrial = trial;
    current.Placements.TryRegions(trial);
  }

  private RegionArrangementDto TurnedToward(RegionHandleDrag dragged, RegionArrangementDto saved, Point mapPoint)
  {
    Point center = current.Placements.Regions.Outlines[dragged.ChangedKey].Pose.Center;
    double turnAround = dragged.Outline.Pose.Rotation - (saved.Rotation ?? 0);
    return saved with { Rotation = RegionHandles.TurnedTo(center, mapPoint, turnAround) };
  }

  // Its center may have moved since the drag started, when the layout places it.
  private RegionArrangementDto SizedTo(RegionHandleDrag dragged, RegionArrangementDto saved, Point mapPoint)
  {
    Vector centerMoved = current.Placements.Regions.Outlines[dragged.ChangedKey].Pose.Center - dragged.Outline.Pose.Center;
    Size least = RegionNameSizeOf(BoxWithKey(dragged.ChangedKey)!);
    Size size = RegionHandles.ResizedBy(dragged.Handle, dragged.Outline, dragged.From, mapPoint - centerMoved, least);
    return WithSize(dragged, saved, size);
  }

  private static RegionArrangementDto WithSize(RegionHandleDrag dragged, RegionArrangementDto arrangement, Size size)
  {
    return dragged.SizesMiddle
      ? arrangement with { MiddleWidth = size.Width, MiddleHeight = size.Height }
      : arrangement with { Width = size.Width, Height = size.Height };
  }

  // The region would grow to hold a part that's too small for what's in it, so the border stops there.
  private void DragBorder(RegionHandleDrag dragged, Point mapPoint)
  {
    DivisionNeeds needs = dragged.Needs!;
    IReadOnlyList<double?> shares = RegionSlicer.ShareAt(dragged.Outline, needs.Order, needs.FreeArea, dragged.Handle.Border, mapPoint);
    Dictionary<string, RegionArrangementDto> changed = new Dictionary<string, RegionArrangementDto>();
    for (int index = 0; index < shares.Count; index++)
    {
      if (shares[index] != needs.Order[index].Share)
      {
        changed[needs.Keys[index]] = new RegionArrangementDto(Share: shares[index]);
      }
    }

    RegionTrial? before = handleTrial;
    TryHandle(new RegionTrial(changed));
    if (current.Placements.Regions.Outlines[dragged.ChangedKey].Area > dragged.Outline.Area * GrownShare)
    {
      handleTrial = before;
      current.Placements.TryRegions(before);
    }
  }

  // Saves how the region was sized or turned. If that's refused, it goes back to how it was.
  private async void FinishHandleDrag()
  {
    LayOutHandleDrag();
    RegionHandleDrag dragged = handleDrag!;
    RegionTrial? trial = handleTrial;
    handleDrag = null;
    handleTrial = null;
    if (trial is null || trial.Arrangements.Count == 0 || Level is null)
    {
      current.Placements.ForgetFreeSpots();
      return;
    }

    BoxPlacements placements = current.Placements;
    List<RegionPlaceDto> places = trial.Arrangements.Select(changed => PlaceTried(dragged, changed.Key, changed.Value)).ToList();
    bool isArranged = await Level.ArrangeRegions(places);
    if (!isArranged)
    {
      placements.ForgetFreeSpots();
    }

    InvalidateVisual();
  }

  // The size saved is the one drawn, which is bigger than the one tried when that didn't hold everything.
  private RegionPlaceDto PlaceTried(RegionHandleDrag dragged, string key, RegionArrangementDto tried)
  {
    RegionArrangementDto arrangement = tried;
    if (dragged.Handle.Part is RegionHandlePart.OuterEdge or RegionHandlePart.InnerEdge)
    {
      RegionOutline drawn = current.Placements.Regions.Outlines[key];
      Size size = dragged.SizesMiddle ? drawn.MiddleOutline!.Size : drawn.Size;
      arrangement = WithSize(dragged, tried, size);
    }

    return new RegionPlaceDto(BoxWithKey(key)!.RegionId!, arrangement);
  }

  private void ShowHandleCursor(Point mapPoint)
  {
    if (RegionWithHandles() is null)
    {
      Cursor = null;
      return;
    }

    RegionHandle? handle = RegionHandleAt(mapPoint, BoxAt(mapPoint));
    Cursor = handle?.Part switch
    {
      null => null,
      RegionHandlePart.Anchor => TurningCursor,
      _ => SizingCursor,
    };
  }

  // Squares on the edge where it's crossed by the region's own directions, and the anchor above it.
  private void DrawRegionHandles(DrawingContext context)
  {
    if (RegionWithHandles() is not MapBoxViewModel region || AnchorSpotOf(region.Key) is not Point anchor)
    {
      return;
    }

    RegionOutline outline = current.Placements.Regions.Outlines[region.Key];
    Pen pen = new Pen(SelectedBorder, BorderThickness / Viewport.Zoom);
    context.DrawLine(pen, outline.SpotAtDepth(0, 0), anchor);
    double radius = AnchorRadius / Viewport.Zoom;
    context.DrawEllipse(HandleFill, pen, anchor, radius, radius);

    if (!region.IsExpanded)
    {
      return;
    }

    double size = HandleSize / Viewport.Zoom;
    foreach (Point spot in RegionHandles.EdgeSpotsOf(outline))
    {
      Rect square = new Rect(spot.X - (size / 2), spot.Y - (size / 2), size, size);
      context.DrawRectangle(HandleFill, pen, square);
    }
  }
}
