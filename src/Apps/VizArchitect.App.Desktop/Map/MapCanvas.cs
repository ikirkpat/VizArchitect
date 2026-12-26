using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Draws the boxes and lines of the map level shown itself, at the spots <see cref="BoxPlacements"/> keeps and
/// through a <see cref="MapViewport"/>. Turns pointer input into selecting, panning, zooming and
/// moving boxes. Drawing every box in one control keeps large maps fast.
/// </summary>
/// <remarks>
/// It keeps a <see cref="LevelScreenState"/> for each level it has shown, for as long as that
/// level exists, so each level's boxes stay where they were. Going down a level starts at the
/// starting view; going back up shows the level as it was left.
/// </remarks>
public sealed partial class MapCanvas : Control
{
  /// <summary>The map level shown: its boxes and selection.</summary>
  public static readonly StyledProperty<MapLevelViewModel?> LevelProperty =
    AvaloniaProperty.Register<MapCanvas, MapLevelViewModel?>(nameof(Level));

  /// <summary>Run with the box that's double-clicked, to open it.</summary>
  public static readonly StyledProperty<ICommand?> BoxOpenCommandProperty =
    AvaloniaProperty.Register<MapCanvas, ICommand?>(nameof(BoxOpenCommand));

  /// <summary>Run with a <see cref="PaletteDrop"/> when a palette entry is dropped on the map.</summary>
  public static readonly StyledProperty<ICommand?> PaletteDropCommandProperty =
    AvaloniaProperty.Register<MapCanvas, ICommand?>(nameof(PaletteDropCommand));

  /// <summary>The menu a right-click on empty space opens: actions for the map level shown.</summary>
  public static readonly StyledProperty<ContextMenu?> MapMenuProperty =
    AvaloniaProperty.Register<MapCanvas, ContextMenu?>(nameof(MapMenu));

  /// <summary>The menu a right-click on a box opens: actions for that box's item.</summary>
  public static readonly StyledProperty<ContextMenu?> BoxMenuProperty =
    AvaloniaProperty.Register<MapCanvas, ContextMenu?>(nameof(BoxMenu));

  /// <summary>The menu a right-click on a line opens: actions for that line's link.</summary>
  public static readonly StyledProperty<ContextMenu?> LineMenuProperty =
    AvaloniaProperty.Register<MapCanvas, ContextMenu?>(nameof(LineMenu));

  /// <summary>Defines <see cref="HiddenLabels"/>.</summary>
  public static readonly StyledProperty<IReadOnlyCollection<string>?> HiddenLabelsProperty =
    AvaloniaProperty.Register<MapCanvas, IReadOnlyCollection<string>?>(nameof(HiddenLabels));

  /// <summary>Defines <see cref="LayoutOrientation"/>.</summary>
  public static readonly StyledProperty<LayoutOrientation> LayoutOrientationProperty =
    AvaloniaProperty.Register<MapCanvas, LayoutOrientation>(nameof(LayoutOrientation));

  private const double BoxCornerRadius = 6;
  private const double FontSize = 14;
  private const double KindLabelFontSize = 11;
  private const double KindLabelGap = 2;
  private const double BaseTypesFontSize = 10;
  private const double BaseTypesGap = 1;
  private const double ToggleSize = 14;
  private const double ToggleInset = 4;
  private const double ToggleStroke = 1.5;
  private const double BorderThickness = 1;
  private const double SelectedBorderThickness = 3;
  private const double DragThreshold = LinkGesture.DragThreshold;
  private const double TextSideRoom = (2 * ToggleInset) + ToggleSize;
  private const double TextVerticalRoom = 12;

  private static readonly IBrush BoxBorder = new SolidColorBrush(Color.FromRgb(0x4A, 0x6F, 0x9C));
  private static readonly IBrush SelectedBorder = new SolidColorBrush(Color.FromRgb(0xE0, 0x7A, 0x1F));
  private static readonly IBrush DropTargetBorder = new SolidColorBrush(Color.FromRgb(0x1E, 0x6F, 0xD9));
  private static readonly IBrush TextColor = new SolidColorBrush(Color.FromRgb(0x1C, 0x2A, 0x3A));
  private static readonly IBrush KindLabelColor = new SolidColorBrush(Color.FromRgb(0x5A, 0x67, 0x78));

  /// <summary>
  /// The fill of a box in the scope looked at, of the open system: the system's and a component's
  /// boxes, and on a code level the nodes inside its scope. A slightly darker blue.
  /// </summary>
  public static readonly IBrush OwnedBoxFill = new SolidColorBrush(Color.FromRgb(0x9D, 0xBC, 0xE6));

  /// <summary>
  /// The fill of a box from elsewhere in the open system, outside the scope looked at: another
  /// build unit, or a node elsewhere in the same build unit. A light blue.
  /// </summary>
  public static readonly IBrush OtherOwnedBoxFill = new SolidColorBrush(Color.FromRgb(0xB8, 0xD0, 0xEE));

  /// <summary>
  /// The fill of an expanded box below its header: none, so the map shows through behind the boxes
  /// inside it. Its header keeps the box's usual fill.
  /// </summary>
  public static readonly IBrush ExpandedBoxFill = Brushes.Transparent;

  /// <summary>How opaque the cut code item's box, and the boxes inside it, are drawn: faded.</summary>
  public const double CutBoxOpacity = 0.45;

  /// <summary>The fill of an external system's or external package's box: gray.</summary>
  public static readonly IBrush ExternalBoxFill = new SolidColorBrush(Color.FromRgb(0xE2, 0xE2, 0xE2));

  private readonly ConditionalWeakTable<MapLevelViewModel, LevelScreenState> levelStates =
    new ConditionalWeakTable<MapLevelViewModel, LevelScreenState>();

  private LevelScreenState current = new LevelScreenState(ClosedSizeOf);
  private MapLevelViewModel? watchedLevel;
  private bool arePlacementsStale;
  private PointerDrag drag = PointerDrag.None;
  private Point dragStartPosition;
  private Point lastPointerPosition;

  static MapCanvas()
  {
    FocusableProperty.OverrideDefaultValue<MapCanvas>(true);
    AffectsRender<MapCanvas>(HiddenLabelsProperty);
  }

  /// <summary>
  /// Creates the canvas, taking drops from the palette.
  /// </summary>
  public MapCanvas()
  {
    DragDrop.SetAllowDrop(this, true);
    AddHandler(DragDrop.DragOverEvent, OnDragOver);
    AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
    AddHandler(DragDrop.DropEvent, OnDrop);
  }

  private enum PointerDrag
  {
    None,
    Panning,
    MovingBox,
    SelectingArea,
    Resizing,
    Rotating,
  }

  /// <summary>
  /// The map level shown.
  /// </summary>
  public MapLevelViewModel? Level
  {
    get => GetValue(LevelProperty);
    set => SetValue(LevelProperty, value);
  }

  /// <summary>
  /// Run with the box that's double-clicked, to open it.
  /// </summary>
  public ICommand? BoxOpenCommand
  {
    get => GetValue(BoxOpenCommandProperty);
    set => SetValue(BoxOpenCommandProperty, value);
  }

  /// <summary>
  /// Run with a <see cref="PaletteDrop"/> when a palette entry is dropped on the map.
  /// </summary>
  public ICommand? PaletteDropCommand
  {
    get => GetValue(PaletteDropCommandProperty);
    set => SetValue(PaletteDropCommandProperty, value);
  }

  /// <summary>
  /// The menu a right-click on empty space opens: actions for the map level shown.
  /// </summary>
  public ContextMenu? MapMenu
  {
    get => GetValue(MapMenuProperty);
    set => SetValue(MapMenuProperty, value);
  }

  /// <summary>
  /// The menu a right-click on a box opens: actions for that box's item. The box is selected
  /// first, so the menu acts on the selected box.
  /// </summary>
  public ContextMenu? BoxMenu
  {
    get => GetValue(BoxMenuProperty);
    set => SetValue(BoxMenuProperty, value);
  }

  /// <summary>
  /// The menu a right-click on a line opens: actions for that line's link. The line is selected
  /// first, so the menu acts on the selected line.
  /// </summary>
  public ContextMenu? LineMenu
  {
    get => GetValue(LineMenuProperty);
    set => SetValue(LineMenuProperty, value);
  }

  /// <summary>
  /// The names of the patterns whose lines are drawn without their label.
  /// </summary>
  public IReadOnlyCollection<string>? HiddenLabels
  {
    get => GetValue(HiddenLabelsProperty);
    set => SetValue(HiddenLabelsProperty, value);
  }

  /// <summary>
  /// Which way View → Layout lays boxes out. Each level is laid out again that way the next time
  /// it's shown after a change.
  /// </summary>
  public LayoutOrientation LayoutOrientation
  {
    get => GetValue(LayoutOrientationProperty);
    set => SetValue(LayoutOrientationProperty, value);
  }

  /// <summary>
  /// Where each box on the level shown is, in map units, keyed by the box's key.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> LaidOutBoxes
  {
    get
    {
      SyncPlacements();
      return current.Placements.All;
    }
  }

  /// <summary>
  /// Where a box's +/− toggle is drawn, in map units, or null when it has none: only boxes with
  /// contents on code levels, and regions, can be expanded in place.
  /// </summary>
  public Rect? ToggleSpotOf(string boxKey) => ToggleSpotOf(BoxWithKey(boxKey));

  // Drawing and clicks pass the box they already have, rather than finding it by key again.
  private Rect? ToggleSpotOf(MapBoxViewModel? box)
  {
    if (box?.HasToggle != true || !LaidOutBoxes.TryGetValue(box.Key, out Rect bounds))
    {
      return null;
    }

    if (box.IsRegion)
    {
      return RegionToggleSpotOf(box);
    }

    if (LabelLineSpotOf(box.Key) is Rect line)
    {
      return ToggleOnLine(line);
    }

    return new Rect(bounds.Right - ToggleInset - ToggleSize, bounds.Top + ToggleInset, ToggleSize, ToggleSize);
  }

  /// <summary>
  /// The «kind» label drawn above a box's name, or null when it has none or isn't on the level.
  /// </summary>
  public string? KindLabelOf(string boxKey) => BoxWithKey(boxKey)?.KindLabel;

  /// <summary>
  /// The shape a box is drawn with, or null when it isn't on the level.
  /// </summary>
  public BoxShape? ShapeOf(string boxKey) => BoxWithKey(boxKey)?.Shape;

  /// <summary>
  /// How far the level shown is zoomed and panned. Turns map points into screen points and back.
  /// </summary>
  public MapViewport Viewport => current.Viewport;

  /// <inheritdoc />
  public override void Render(DrawingContext context)
  {
    // A transparent fill lets empty space take pointer input.
    context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));

    using (context.PushTransform(Viewport.Transform))
    {
      DrawRegions(context);
      DrawLines(context);
      foreach (MapBoxViewModel box in AllCurrentBoxes().Where(candidate => !candidate.IsRegion))
      {
        if (!LaidOutBoxes.TryGetValue(box.Key, out Rect bounds) || current.Placements.IsLabelLine(box.Key))
        {
          continue;
        }

        DrawBox(context, box, bounds);
      }

      DrawLabelLines(context);
      DrawLineLabels(context);
      DrawHoverIcons(context);
      DrawLinkBeingDrawn(context);
      DrawSelectionArea(context);
      DrawRegionHandles(context);
    }

    DrawCommentMarkers(context);
    DrawViewedComponentDropFrame(context);
  }

  /// <inheritdoc />
  protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
  {
    base.OnPropertyChanged(change);

    if (change.Property == MapMenuProperty || change.Property == BoxMenuProperty || change.Property == LineMenuProperty)
    {
      ClosesOnItemClick(change.GetOldValue<ContextMenu?>(), change.GetNewValue<ContextMenu?>());
      return;
    }

    if (change.Property == LayoutOrientationProperty)
    {
      MarkPlacementsStale();
      return;
    }

    if (change.Property != LevelProperty)
    {
      return;
    }

    current = StateOf(Level);
    hoveredBox = null;
    if (IsGoingDown(change.GetOldValue<MapLevelViewModel?>(), Level))
    {
      current.Viewport.Reset();
    }

    Level?.NoteView(current.Viewport.SpotOf());
    WatchLevel(Level);
    MarkPlacementsStale();
  }

  /// <inheritdoc />
  protected override Size MeasureOverride(Size availableSize)
  {
    double width = FiniteOrZero(availableSize.Width);
    double height = FiniteOrZero(availableSize.Height);
    return new Size(width, height);
  }

  /// <inheritdoc />
  protected override void OnPointerPressed(PointerPressedEventArgs args)
  {
    base.OnPointerPressed(args);

    Focus();
    if (HandleCommentPress(args))
    {
      return;
    }

    if (Level?.IsBusy == true)
    {
      StartPanWhileBusy(args);
      return;
    }

    Point pressedAt = MapPointOf(args);
    if (HandleLinkPress(args, pressedAt))
    {
      return;
    }

    MapBoxViewModel? pressedBox = BoxAt(pressedAt);
    if (pressedBox is null && HandleLinePress(args, pressedAt))
    {
      return;
    }

    PointerPointProperties buttons = args.GetCurrentPoint(this).Properties;
    if (buttons.IsMiddleButtonPressed)
    {
      // A middle-click opens the box in a tab behind and leaves the selection as it was.
      if (pressedBox is not null)
      {
        OpenBox(pressedBox, OpenWay.NewTabBehind);
      }

      return;
    }

    if (buttons.IsRightButtonPressed)
    {
      Level?.SelectForMenu(pressedBox);
      OpenMenu(pressedAt, pressedBox);
      return;
    }

    if (buttons.IsLeftButtonPressed && HandleRegionHandlePress(args, pressedAt, pressedBox))
    {
      return;
    }

    SelectPressed(args, pressedBox);

    if (buttons.IsLeftButtonPressed && HandleTogglePress(pressedBox, pressedAt))
    {
      return;
    }

    current.Placements.ForgetRightClickSpot();
    if (!buttons.IsLeftButtonPressed)
    {
      return;
    }

    // The command key with the opening double-click opens in a new tab (with Shift, a new
    // window). Its first click toggled the box and its second toggled it back, so the selection
    // is as it was before the double-click.
    bool isDoubleClick = args.ClickCount == OpenGesture.DoubleClickCount;
    OpenWay? way = OpenGesture.WayOf(MouseButton.Left, args.KeyModifiers, args.ClickCount, false);
    if (pressedBox is not null && isDoubleClick && way is not null)
    {
      OpenBox(pressedBox, way.Value);
      return;
    }

    if (pressedBox is null && IsTogglePress(args))
    {
      StartSelectionArea(args);
      return;
    }

    StartDrag(args, pressedBox);
  }

  /// <inheritdoc />
  protected override void OnPointerMoved(PointerEventArgs args)
  {
    base.OnPointerMoved(args);

    Point pointerPosition = args.GetPosition(this);
    if (HandleLinkMove(pointerPosition))
    {
      return;
    }

    if (drag == PointerDrag.None)
    {
      Point mapPoint = Viewport.ToMapPoint(pointerPosition);
      UpdateHover(mapPoint);
      ShowHandleCursor(mapPoint);
    }

    if (drag == PointerDrag.Panning)
    {
      Viewport.PanBy(pointerPosition - lastPointerPosition);
      OnViewMoved();
    }

    if (drag == PointerDrag.MovingBox)
    {
      MoveDraggedBoxes(pointerPosition);
    }

    if (drag == PointerDrag.SelectingArea)
    {
      GrowSelectionArea(pointerPosition);
    }

    if (drag is PointerDrag.Resizing or PointerDrag.Rotating)
    {
      DragHandle(pointerPosition);
    }

    lastPointerPosition = pointerPosition;
  }

  /// <inheritdoc />
  protected override void OnPointerWheelChanged(PointerWheelEventArgs args)
  {
    base.OnPointerWheelChanged(args);

    Point pointerPosition = args.GetPosition(this);
    Viewport.ZoomAt(pointerPosition, args.Delta.Y);
    OnViewMoved();
    args.Handled = true;
  }

  /// <inheritdoc />
  protected override void OnPointerReleased(PointerReleasedEventArgs args)
  {
    base.OnPointerReleased(args);

    if (HandleLinkRelease(args))
    {
      return;
    }

    if (drag == PointerDrag.SelectingArea)
    {
      FinishSelectionArea();
    }

    if (drag == PointerDrag.MovingBox)
    {
      DropDraggedStep(MapPointOf(args));
      FinishMovingBoxes(MapPointOf(args));
    }

    if (drag is PointerDrag.Resizing or PointerDrag.Rotating)
    {
      FinishHandleDrag();
    }

    drag = PointerDrag.None;
    args.Pointer.Capture(null);
  }

  // On a method flow, a step dragged onto another node moves there in its member's flow. The drag
  // itself only moves the box on screen; Core is asked once, on release. Only a drag of one step
  // moves it.
  private void DropDraggedStep(Point releasePoint)
  {
    if (Level is not MethodFlowLevelViewModel flow || !isPastDragThreshold || draggedKeys.Count != 1)
    {
      return;
    }

    MapBoxViewModel? dragged = BoxWithKey(draggedKeys[0]);
    if (dragged?.FlowPath is null)
    {
      return;
    }

    string? targetKey = current.Placements.BoxAt(releasePoint, dragged.Key);
    if (BoxWithKey(targetKey) is MapBoxViewModel target && target.FlowPath is not null)
    {
      flow.MoveStep(dragged, target);
    }
  }


  private static double FiniteOrZero(double length)
  {
    if (double.IsInfinity(length))
    {
      return 0;
    }

    return length;
  }

  private void OpenMenu(Point pressedAt, MapBoxViewModel? pressedBox)
  {
    if (Level is null)
    {
      return;
    }

    if (pressedBox is null or { IsRegion: true } && EmptyMiddleSpotAt(pressedAt) is MapDropSpot middleSpot)
    {
      Level.MenuSpot = middleSpot;
      OpenIfItShowsAnything(pressedBox is null ? MapMenu : BoxMenu, pressedBox is null ? Level.MapMenuItems : Level.BoxMenuItems);
      return;
    }

    if (pressedBox is not null)
    {
      Level.MenuSpot = MenuSpotIn(pressedBox, pressedAt);
      OpenIfItShowsAnything(BoxMenu, Level.BoxMenuItems);
      return;
    }

    Level.MenuSpot = new MapDropSpot(pressedAt.X, pressedAt.Y);
    if (OpenIfItShowsAnything(MapMenu, Level.MapMenuItems))
    {
      current.Placements.PlaceNextNewAt(pressedAt);
    }
  }

  // A region added over a hollow one's empty middle goes in that.
  private MapDropSpot? EmptyMiddleSpotAt(Point pressedAt)
  {
    string? outerKey = RegionDrop.EmptyMiddleAt(pressedAt, current.Placements, Level!.Boxes);
    return outerKey is null ? null : new MapDropSpot(pressedAt.X, pressedAt.Y, SurroundedById: BoxWithKey(outerKey)!.RegionId);
  }

  // Where a region dropped here goes: in the innermost region there, or its empty middle, or on the map.
  private MapDropSpot RegionSpotAt(Point mapPoint)
  {
    SyncPlacements();
    if (EmptyMiddleSpotAt(mapPoint) is MapDropSpot middleSpot)
    {
      return middleSpot;
    }

    RegionDropTarget? under = RegionDrop.InnermostAt(mapPoint, current.Placements, Level!.Boxes);
    MapBoxViewModel? region = under?.RegionKey is string key ? BoxWithKey(key) : null;
    return region is null ? new MapDropSpot(mapPoint.X, mapPoint.Y) : MenuSpotIn(region, mapPoint);
  }

  // In a region, the spot is measured from its center, the way it's turned, as a nested region's is.
  private MapDropSpot MenuSpotIn(MapBoxViewModel box, Point pressedAt)
  {
    if (!current.Placements.Regions.Outlines.TryGetValue(box.Key, out RegionOutline? outline))
    {
      return new MapDropSpot(pressedAt.X, pressedAt.Y);
    }

    Point offset = RegionGeometry.OffsetFrom(pressedAt, new[] { outline.Pose });
    return new MapDropSpot(offset.X, offset.Y, box.RegionId);
  }

  // A menu with no entries isn't opened at all. Returns whether it was opened.
  private bool OpenIfItShowsAnything(ContextMenu? menu, IReadOnlyList<MapMenuItemViewModel> items)
  {
    if (menu is null || Level is null || !Level.HasMenuItems(items))
    {
      return false;
    }

    menu.Open(this);
    return true;
  }

  /// <summary>
  /// Takes in a palette entry dropped at <paramref name="viewPoint"/>, a point on the canvas: runs
  /// <see cref="PaletteDropCommand"/>, and the box it adds goes where it was dropped.
  /// </summary>
  public void DropPaletteItem(PaletteItemViewModel item, Point viewPoint)
  {
    Point mapPoint = Viewport.ToMapPoint(viewPoint);
    MapBoxViewModel? into = BoxAt(mapPoint);
    MapLineViewModel? onLine = into is null ? LineAt(mapPoint) : null;
    MapDropSpot dropSpot = item.Kind == PaletteItemKind.Region ? RegionSpotAt(mapPoint) : new MapDropSpot(mapPoint.X, mapPoint.Y);
    PaletteDrop drop = new PaletteDrop(item, dropSpot, into, onLine);
    if (PaletteDropCommand is null || !PaletteDropCommand.CanExecute(drop))
    {
      return;
    }

    PaletteDropCommand.Execute(drop);
    if (Level?.TakePendingDropSpot() is MapDropSpot spot)
    {
      current.Placements.PlaceNextNewAt(new Point(spot.X, spot.Y));
    }
  }

  private void OnDragOver(object? sender, DragEventArgs args)
  {
    bool isPaletteItem = args.DataTransfer.Contains(PaletteDragFormat.Item);
    bool canTakeIt = isPaletteItem && Level?.IsBusy != true;
    args.DragEffects = canTakeIt ? DragDropEffects.Copy : DragDropEffects.None;
    if (!canTakeIt)
    {
      ClearDropTarget();
      return;
    }

    ShowDropTargetAt(args.GetPosition(this));
  }

  private void OnDragLeave(object? sender, DragEventArgs args)
  {
    ClearDropTarget();
  }

  private void OnDrop(object? sender, DragEventArgs args)
  {
    ClearDropTarget();
    PaletteItemViewModel? item = args.DataTransfer.TryGetValue(PaletteDragFormat.Item);
    if (item is null)
    {
      return;
    }

    DropPaletteItem(item, args.GetPosition(this));
  }

  private void OpenBox(MapBoxViewModel box, OpenWay way)
  {
    BoxOpenRequest request = new BoxOpenRequest(box, way);
    if (BoxOpenCommand is null || !BoxOpenCommand.CanExecute(request))
    {
      return;
    }

    BoxOpenCommand.Execute(request);
  }

  // While a map action runs, the map only pans and zooms: a left press anywhere starts a pan.
  private void StartPanWhileBusy(PointerPressedEventArgs args)
  {
    if (!args.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
    {
      return;
    }

    StartDrag(args, null);
  }

  private void StartDrag(PointerPressedEventArgs args, MapBoxViewModel? pressedBox)
  {
    dragStartPosition = args.GetPosition(this);
    lastPointerPosition = dragStartPosition;
    args.Pointer.Capture(this);

    if (pressedBox is null)
    {
      drag = PointerDrag.Panning;
      return;
    }

    StartMovingBoxes(pressedBox);
  }

  // A small wobble while clicking a box shouldn't move it.
  private static bool IsPastDragThreshold(Vector screenDistance)
  {
    bool isPastHorizontally = Math.Abs(screenDistance.X) > DragThreshold;
    bool isPastVertically = Math.Abs(screenDistance.Y) > DragThreshold;
    return isPastHorizontally || isPastVertically;
  }

  private Point MapPointOf(PointerEventArgs args) => Viewport.ToMapPoint(args.GetPosition(this));

  private MapBoxViewModel? BoxAt(Point mapPoint)
  {
    SyncPlacements();
    string? key = current.Placements.BoxAt(mapPoint);
    return BoxWithKey(key);
  }

  private MapBoxViewModel? BoxWithKey(string? key) => AllCurrentBoxes().FirstOrDefault(box => box.Key == key);

  // A click on a box's +/− toggle expands or collapses it. Returns whether there was one there.
  private bool HandleTogglePress(MapBoxViewModel? pressedBox, Point pressedAt)
  {
    if (Level is null || pressedBox is null)
    {
      return false;
    }

    Rect? toggle = ToggleSpotOf(pressedBox);
    if (toggle is null || !toggle.Value.Contains(pressedAt))
    {
      return false;
    }

    if (pressedBox.ShowsContents)
    {
      Level.CollapseCommand.Execute(pressedBox);
    }
    else
    {
      Level.ExpandCommand.Execute(pressedBox);
    }

    return true;
  }

  private IEnumerable<MapBoxViewModel> AllCurrentBoxes()
  {
    if (Level is null)
    {
      return Enumerable.Empty<MapBoxViewModel>();
    }

    return Level.AllBoxes;
  }

  private IEnumerable<MapBoxViewModel> CurrentBoxes()
  {
    if (Level is null)
    {
      return Enumerable.Empty<MapBoxViewModel>();
    }

    return Level.Boxes;
  }

  // Going down a level starts at the starting view; going back up shows the level as it was left.
  private static bool IsGoingDown(MapLevelViewModel? from, MapLevelViewModel? to)
  {
    if (from is null || to is null)
    {
      return false;
    }

    return to.Depth > from.Depth;
  }

  /// <summary>
  /// Takes where another window's canvas put each level's boxes, for a window just opened from it.
  /// The two are separate from then on.
  /// </summary>
  /// <param name="source">The canvas of the window it was opened from.</param>
  /// <param name="sameLevelIn">This window's level for the same place as one of the source's, or null for none.</param>
  public void CopyLayoutFrom(MapCanvas source, Func<MapLevelViewModel, MapLevelViewModel?> sameLevelIn)
  {
    foreach (KeyValuePair<MapLevelViewModel, LevelScreenState> entry in source.levelStates)
    {
      MapLevelViewModel? same = sameLevelIn(entry.Key);
      if (same is null)
      {
        continue;
      }

      BoxPlacements sourcePlacements = entry.Value.Placements;
      StateOf(same).Placements.CopyFrom(sourcePlacements);
    }

    current = StateOf(Level);
    MarkPlacementsStale();
  }

  private LevelScreenState StateOf(MapLevelViewModel? level)
  {
    if (level is null)
    {
      return new LevelScreenState(ClosedSizeOf);
    }

    return levelStates.GetValue(level, _ => new LevelScreenState(ClosedSizeOf));
  }

  private void WatchLevel(MapLevelViewModel? level)
  {
    if (watchedLevel is not null)
    {
      watchedLevel.Boxes.CollectionChanged -= OnBoxesChanged;
      watchedLevel.Lines.CollectionChanged -= OnLinesChanged;
      watchedLevel.ViewRequested -= OnViewRequested;
      watchedLevel.PropertyChanged -= OnLevelPropertyChanged;
    }

    watchedLevel = level;
    if (watchedLevel is not null)
    {
      watchedLevel.Boxes.CollectionChanged += OnBoxesChanged;
      watchedLevel.Lines.CollectionChanged += OnLinesChanged;
      watchedLevel.ViewRequested += OnViewRequested;
      watchedLevel.PropertyChanged += OnLevelPropertyChanged;
    }

    WatchComments(watchedLevel);
  }

  private void OnLevelPropertyChanged(object? sender, PropertyChangedEventArgs args)
  {
    if (args.PropertyName is nameof(MapLevelViewModel.Selection) or nameof(MapLevelViewModel.CutNode))
    {
      InvalidateVisual();
    }

    if (args.PropertyName == nameof(MapLevelViewModel.Linking))
    {
      OnLinkingChanged();
    }
  }

  // A level rebuilds its box list by clearing and refilling it, so placements catch up
  // once, the next time they're read, rather than on every collection event.
  private void OnBoxesChanged(object? sender, NotifyCollectionChangedEventArgs args) => MarkPlacementsStale();

  private void OnLinesChanged(object? sender, NotifyCollectionChangedEventArgs args) => InvalidateVisual();

  private void OnViewRequested(object? sender, MapViewRequest request)
  {
    if (request == MapViewRequest.CenterOnSelectedBox)
    {
      CenterOnSelectedBox();
      return;
    }

    if (request == MapViewRequest.RestoreView)
    {
      RestorePendingView();
      return;
    }

    if (request == MapViewRequest.ResetLayout)
    {
      current.Placements.Clear();
      MarkPlacementsStale();
    }

    FitToView();
  }

  // Pans so the selected boxes and lines are in the middle of the view, keeping the zoom: the
  // middle of the area holding them all, a line counting by its label's spot.
  private void CenterOnSelectedBox()
  {
    List<Rect> selected = (Level?.Selection.ShownBoxes() ?? Array.Empty<MapBoxViewModel>())
      .Where(box => LaidOutBoxes.ContainsKey(box.Key))
      .Select(box => LaidOutBoxes[box.Key])
      .ToList();
    IReadOnlyList<MapLineViewModel> selectedLines = Level?.Selection.ShownLines() ?? Array.Empty<MapLineViewModel>();
    IEnumerable<Rect> lineSpots = DrawnLines
      .Where(drawn => selectedLines.Contains(drawn.Line))
      .Select(drawn => new Rect(drawn.LabelSpot, drawn.LabelSpot));
    selected.AddRange(lineSpots);
    if (selected.Count == 0)
    {
      return;
    }

    Rect area = selected.Aggregate((first, second) => first.Union(second));
    Viewport.CenterOn(area.Center, Bounds.Size);
    OnViewMoved();
  }

  // Zooms and pans back to the view the level asked for.
  private void RestorePendingView()
  {
    if (Level?.PendingView is not MapViewSpot spot)
    {
      return;
    }

    Viewport.MoveTo(spot);
    OnViewMoved();
  }

  // The level keeps how far it's zoomed and panned, so Back can bring that view back.
  private void OnViewMoved()
  {
    Level?.NoteView(Viewport.SpotOf());
    InvalidateVisual();
  }

  // Zooms and pans so every box on the level shown is in view. Does nothing on an empty level.
  private void FitToView()
  {
    IReadOnlyDictionary<string, Rect> boxes = LaidOutBoxes;
    if (boxes.Count == 0)
    {
      return;
    }

    Rect content = boxes.Values.Aggregate((all, box) => all.Union(box));
    Viewport.FitTo(content, Bounds.Size);
    OnViewMoved();
  }

  private void MarkPlacementsStale()
  {
    arePlacementsStale = true;
    InvalidateVisual();
  }

  private void SyncPlacements()
  {
    if (!arePlacementsStale)
    {
      return;
    }

    arePlacementsStale = false;
    List<MapBoxViewModel> boxes = CurrentBoxes().ToList();
    current.Placements.Orientation = LayoutOrientation;
    if (Level is MethodFlowLevelViewModel)
    {
      current.Placements.SyncFlow(boxes);
      return;
    }

    IReadOnlySet<string> foldedKeys = FoldedKeysNow(boxes);
    current.Placements.Sync(boxes, foldedKeys, Level?.HiddenLayers ?? Array.Empty<MapBoxViewModel>());
  }

  // The boxes that fold into their only child, on a level that folds them; the lines drawn decide
  // which boxes are kept apart.
  private IReadOnlySet<string> FoldedKeysNow(IReadOnlyList<MapBoxViewModel> boxes)
  {
    if (Level is null || !Level.FoldsBoxes)
    {
      return new HashSet<string>();
    }

    HashSet<string> lineEndKeys = new HashSet<string>();
    foreach (MapLineViewModel line in Level.Lines)
    {
      lineEndKeys.Add(line.SourceKey);
      lineEndKeys.Add(line.TargetKey);
    }

    return BoxFolding.FoldedKeys(boxes, lineEndKeys);
  }

  // What's behind a box's contents: its usual fill, none below the header while it's expanded, or a
  // hint of a region's color.
  private static IBrush ContentFillOf(MapBoxViewModel box)
  {
    if (box.IsRegion)
    {
      return RegionFillOf(box);
    }

    if (box.IsExpanded)
    {
      return ExpandedBoxFill;
    }

    return FillOf(box);
  }

  // An expanded box's header: its full width, from its top down past its text.
  private Rect HeaderOf(MapBoxViewModel box, Rect bounds)
  {
    double height = current.Placements.HeaderHeightOf(box);
    return new Rect(bounds.Left, bounds.Top, bounds.Width, height);
  }

  // Under a plan, a changed box of the open system takes its plan color; an external one stays
  // gray and takes a plan-colored border instead.
  private static IBrush FillOf(MapBoxViewModel box)
  {
    bool isInScope = box.Ownership == BoxOwnership.Owned;
    IBrush? planFill = PlanBrushes.FillOf(box.PlanLook, isInScope);
    if (planFill is not null && box.Ownership != BoxOwnership.External)
    {
      return planFill;
    }

    switch (box.Ownership)
    {
      case BoxOwnership.External:
        return ExternalBoxFill;
      case BoxOwnership.OtherOwned:
        return OtherOwnedBoxFill;
      default:
        return OwnedBoxFill;
    }
  }

  private static double BorderThicknessOf(BoxLook look)
  {
    if (look == BoxLook.Normal)
    {
      return BorderThickness;
    }

    return SelectedBorderThickness;
  }

  // The cut code item's box, and the boxes inside it, are drawn faded with a dashed outline, until
  // it's pasted or the cut is cleared.
  private void DrawBox(DrawingContext context, MapBoxViewModel box, Rect bounds)
  {
    if (!box.IsCut)
    {
      DrawBoxAsIs(context, box, bounds);
      return;
    }

    using (context.PushOpacity(CutBoxOpacity))
    {
      DrawBoxAsIs(context, box, bounds);
    }
  }

  private void DrawBoxAsIs(DrawingContext context, MapBoxViewModel box, Rect bounds)
  {
    BoxLook look = LookOf(box.Key, box);
    IBrush borderBrush = BorderOf(box, look);
    double borderThickness = BorderThicknessOf(look);
    Pen border = new Pen(borderBrush, borderThickness, BorderDashesOf(box));
    if (box.Shape == BoxShape.ClassBox)
    {
      DrawClassFrame(context, box, bounds, border);
      return;
    }

    double cornerRadius = CornerRadiusOf(box.Shape, bounds);
    if (box.IsExpanded)
    {
      DrawHeaderFill(context, box, bounds, cornerRadius);
    }

    IBrush contentFill = ContentFillOf(box);
    if (HasFlowOutline(box.Shape))
    {
      DrawFlowOutline(context, box.Shape, contentFill, border, bounds);
    }
    else
    {
      context.DrawRectangle(contentFill, border, bounds, cornerRadius, cornerRadius);
    }

    if (box.IsExpanded)
    {
      DrawHeaderDivider(context, box, bounds);
    }

    if (IsFoldedBoxLastLevel(box))
    {
      return;
    }

    BoxTexts texts = TextsOf(box, bounds);
    if (texts.KindLabel is not null)
    {
      context.DrawText(texts.KindLabel, texts.KindLabelOrigin);
    }

    context.DrawText(texts.Name, texts.NameOrigin);
    if (texts.BaseTypes is not null)
    {
      context.DrawText(texts.BaseTypes, texts.BaseTypesOrigin);
    }

    DrawToggle(context, box);
    DrawStatus(context, box, bounds);
  }

  /// <summary>
  /// How opaque a box on the level shown is drawn: <see cref="CutBoxOpacity"/> for the cut code
  /// item's box and those inside it, otherwise 1.
  /// </summary>
  public double OpacityOf(string boxKey)
  {
    MapBoxViewModel box = Level!.AllBoxes.Single(candidate => candidate.Key == boxKey);
    return box.IsCut ? CutBoxOpacity : 1;
  }

  /// <summary>
  /// The dashes of a box's outline on the level shown: dashed for a region, and for the cut code
  /// item's box and those inside it, otherwise null (a solid line).
  /// </summary>
  public IDashStyle? BorderDashesOf(string boxKey)
  {
    MapBoxViewModel box = Level!.AllBoxes.Single(candidate => candidate.Key == boxKey);
    return BorderDashesOf(box);
  }

  private static IDashStyle? BorderDashesOf(MapBoxViewModel box) => box.IsCut || box.IsRegion ? DashStyle.Dash : null;

  /// <summary>
  /// What's behind a box's contents on the level shown: its usual fill while it's closed, or
  /// <see cref="ExpandedBoxFill"/> below its header while it's expanded. A hint of its color for a
  /// region.
  /// </summary>
  public IBrush ContentFillOf(string boxKey)
  {
    MapBoxViewModel box = Level!.AllBoxes.Single(candidate => candidate.Key == boxKey);
    return ContentFillOf(box);
  }

  /// <summary>
  /// The header of an expanded box, in map units, drawn with the box's usual fill and a thin line
  /// along its bottom; null while the box is closed, for a region, or when it isn't on the level.
  /// </summary>
  public Rect? HeaderSpotOf(string boxKey)
  {
    MapBoxViewModel? box = BoxWithKey(boxKey);
    if (box is null || box.IsRegion || !box.IsExpanded || !LaidOutBoxes.TryGetValue(boxKey, out Rect bounds))
    {
      return null;
    }

    return HeaderOf(box, bounds);
  }

  // The header gets the box's usual fill, kept inside the box's rounded corners.
  private void DrawHeaderFill(DrawingContext context, MapBoxViewModel box, Rect bounds, double cornerRadius)
  {
    Rect header = HeaderOf(box, bounds);
    RoundedRect outline = new RoundedRect(bounds, cornerRadius);
    using (context.PushClip(outline))
    {
      context.FillRectangle(FillOf(box), header);
    }
  }

  // A thin line under an expanded box's header, in the usual border color whatever its look, so
  // the header reads apart from the area holding its children.
  private void DrawHeaderDivider(DrawingContext context, MapBoxViewModel box, Rect bounds)
  {
    Rect header = HeaderOf(box, bounds);
    Pen divider = new Pen(BoxBorder, BorderThickness);
    context.DrawLine(divider, header.BottomLeft, header.BottomRight);
  }

  /// <summary>
  /// How wide a box's name is on one line, in map units, or null when the box isn't on the level.
  /// </summary>
  public double? NameWidthOf(string boxKey)
  {
    MapBoxViewModel? box = BoxWithKey(boxKey);
    if (box is null)
    {
      return null;
    }

    return LineText(box.Name, FontSize, TextColor).WidthIncludingTrailingWhitespace;
  }

  /// <summary>
  /// Where a type box's base types line is drawn, in map units, or null when it shows none or isn't
  /// on the level.
  /// </summary>
  public Rect? BaseTypesSpotOf(string boxKey)
  {
    MapBoxViewModel? box = BoxWithKey(boxKey);
    if (box is null || !LaidOutBoxes.TryGetValue(boxKey, out Rect bounds))
    {
      return null;
    }

    BoxTexts texts = TextsOf(box, bounds);
    if (texts.BaseTypes is null)
    {
      return null;
    }

    return new Rect(texts.BaseTypesOrigin, new Size(texts.BaseTypes.WidthIncludingTrailingWhitespace, texts.BaseTypes.Height));
  }

  // A box's text, top to bottom: its kind label, its name, and a type's base types. The name gets
  // one line when there are base types, so all three fit in a closed box.
  private BoxTexts TextsOf(MapBoxViewModel box, Rect bounds)
  {
    FormattedText? baseTypes = BaseTypesText(box, bounds);
    int nameLineCount = baseTypes is null ? 2 : 1;
    FormattedText name = BoxText(box.Name, FontSize, TextColor, bounds, nameLineCount);
    FormattedText? kindLabel = KindLabelText(box, bounds);
    double kindLabelHeight = kindLabel is null ? 0 : kindLabel.Height + KindLabelGap;
    double baseTypesHeight = baseTypes is null ? 0 : baseTypes.Height + BaseTypesGap;
    Rect textArea = new Rect(bounds.Left, bounds.Top, bounds.Width, bounds.Height - StatusHeightOf(box));
    double top = TextTopOf(box, textArea, kindLabelHeight + name.Height + baseTypesHeight);

    double left = bounds.X + BoxCornerRadius;
    Point kindLabelOrigin = new Point(left, top);
    Point nameOrigin = new Point(left, top + kindLabelHeight);
    Point baseTypesOrigin = new Point(left, nameOrigin.Y + name.Height + BaseTypesGap);
    return new BoxTexts(kindLabel, kindLabelOrigin, name, nameOrigin, baseTypes, baseTypesOrigin);
  }

  // A closed box has its text in the middle; an expanded one has it at the top, above its children.
  private double TextTopOf(MapBoxViewModel box, Rect bounds, double textHeight)
  {
    if (box.IsExpanded)
    {
      return bounds.Top + ((current.Placements.HeaderHeightOf(box) - textHeight) / 2);
    }

    return bounds.Center.Y - (textHeight / 2);
  }

  private static FormattedText? BaseTypesText(MapBoxViewModel box, Rect bounds)
  {
    if (box.BaseTypesText is null)
    {
      return null;
    }

    FormattedText text = BoxText(box.BaseTypesText, BaseTypesFontSize, KindLabelColor, bounds, 1);
    text.Trimming = TextTrimming.CharacterEllipsis;
    return text;
  }

  // A small square with + to expand or − to collapse.
  private void DrawToggle(DrawingContext context, MapBoxViewModel box)
  {
    Rect? spot = ToggleSpotOf(box);
    if (spot is null)
    {
      return;
    }

    Rect toggle = spot.Value;
    Pen pen = new Pen(BoxBorder, ToggleStroke);
    context.DrawRectangle(Brushes.White, pen, toggle);

    double inset = toggle.Width / 4;
    Point left = new Point(toggle.Left + inset, toggle.Center.Y);
    Point right = new Point(toggle.Right - inset, toggle.Center.Y);
    context.DrawLine(pen, left, right);
    if (box.ShowsContents)
    {
      return;
    }

    Point top = new Point(toggle.Center.X, toggle.Top + inset);
    Point bottom = new Point(toggle.Center.X, toggle.Bottom - inset);
    context.DrawLine(pen, top, bottom);
  }

  private static FormattedText? KindLabelText(MapBoxViewModel box, Rect bounds)
  {
    if (box.KindLabel is null)
    {
      return null;
    }

    return BoxText(box.KindLabel, KindLabelFontSize, KindLabelColor, bounds, 1);
  }

  private static FormattedText BoxText(string text, double fontSize, IBrush color, Rect bounds, int maxLineCount)
  {
    FormattedText formatted = new FormattedText(
      text,
      CultureInfo.CurrentUICulture,
      FlowDirection.LeftToRight,
      Typeface.Default,
      fontSize,
      color);

    formatted.MaxTextWidth = bounds.Width - (2 * BoxCornerRadius);
    formatted.MaxLineCount = maxLineCount;
    formatted.TextAlignment = TextAlignment.Center;
    return formatted;
  }

  // How big a closed box is: the usual size, or bigger so each line of its text fits whole, with
  // room on the sides for the +/− toggle (or a pill's round ends) and room above and below. For a
  // region, only the size of its name.
  private static Size ClosedSizeOf(MapBoxViewModel box)
  {
    if (box.IsRegion)
    {
      return RegionNameSizeOf(box);
    }

    List<FormattedText> lines = OneLineTextsOf(box);
    double widest = lines.Max(line => line.WidthIncludingTrailingWhitespace);
    double textHeight = lines.Sum(line => line.Height) + KindLabelGap + BaseTypesGap;
    double height = Math.Max(BoxPlacements.BoxSize.Height, textHeight + (2 * TextVerticalRoom));
    double sideRoom = box.Shape == BoxShape.Member ? height / 2 : TextSideRoom;
    if (HasFlowOutline(box.Shape))
    {
      sideRoom = FlowSideRoomOf(box.Shape, height);
    }

    double width = Math.Max(BoxPlacements.BoxSize.Width, widest + (2 * sideRoom));
    return new Size(width, height);
  }

  // Each line of a box's text, unwrapped: its kind label, name, base types and status.
  private static List<FormattedText> OneLineTextsOf(MapBoxViewModel box)
  {
    List<FormattedText> lines = new List<FormattedText> { LineText(box.Name, FontSize, TextColor) };
    if (box.KindLabel is not null)
    {
      lines.Add(LineText(box.KindLabel, KindLabelFontSize, KindLabelColor));
    }

    if (box.BaseTypesText is not null)
    {
      lines.Add(LineText(box.BaseTypesText, BaseTypesFontSize, KindLabelColor));
    }

    if (box.StatusText is not null)
    {
      lines.Add(StatusText(box.StatusText));
    }

    return lines;
  }

  // Types are square-cornered and members are pills, so code levels read at a glance.
  private static double CornerRadiusOf(BoxShape shape, Rect bounds)
  {
    switch (shape)
    {
      case BoxShape.Type:
        return 0;
      case BoxShape.Member:
        return bounds.Height / 2;
      default:
        return BoxCornerRadius;
    }
  }

  // A box's text pieces and where each is drawn, in map units.
  private sealed record BoxTexts(
    FormattedText? KindLabel,
    Point KindLabelOrigin,
    FormattedText Name,
    Point NameOrigin,
    FormattedText? BaseTypes,
    Point BaseTypesOrigin);

  // A menu closes once one of its items is clicked. Its own closing can miss when running the item's
  // command changes the menu's items (Hide clears the selection, which rebuilds the box menu), so
  // the item it would close from is already gone.
  private void ClosesOnItemClick(ContextMenu? oldMenu, ContextMenu? newMenu)
  {
    oldMenu?.RemoveHandler(MenuItem.ClickEvent, CloseMenuOnItemClick);
    newMenu?.AddHandler(MenuItem.ClickEvent, CloseMenuOnItemClick, RoutingStrategies.Bubble, true);
  }

  private static void CloseMenuOnItemClick(object? sender, RoutedEventArgs args)
  {
    ContextMenu menu = (ContextMenu)sender!;
    menu.Close();
  }
}
