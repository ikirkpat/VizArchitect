using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Draws the boxes of the map level shown itself, at the spots <see cref="BoxPlacements"/> keeps and
/// through a <see cref="MapViewport"/>. Turns pointer input into selecting, panning, zooming and
/// moving boxes. Drawing every box in one control keeps large maps fast.
/// </summary>
/// <remarks>
/// It keeps a <see cref="LevelScreenState"/> for each level it has shown, for as long as that
/// level exists, so each level's boxes stay where they were. Going down a level starts at the
/// starting view; going back up shows the level as it was left.
/// </remarks>
public sealed class MapCanvas : Control
{
  /// <summary>The map level shown: its boxes and selection.</summary>
  public static readonly StyledProperty<MapLevelViewModel?> LevelProperty =
    AvaloniaProperty.Register<MapCanvas, MapLevelViewModel?>(nameof(Level));

  /// <summary>Run with the box that's double-clicked, to open it.</summary>
  public static readonly StyledProperty<ICommand?> BoxOpenCommandProperty =
    AvaloniaProperty.Register<MapCanvas, ICommand?>(nameof(BoxOpenCommand));

  /// <summary>The menu a right-click on empty space opens: actions for the map level shown.</summary>
  public static readonly StyledProperty<ContextMenu?> MapMenuProperty =
    AvaloniaProperty.Register<MapCanvas, ContextMenu?>(nameof(MapMenu));

  /// <summary>The menu a right-click on a box opens: actions for that box's item.</summary>
  public static readonly StyledProperty<ContextMenu?> BoxMenuProperty =
    AvaloniaProperty.Register<MapCanvas, ContextMenu?>(nameof(BoxMenu));

  private const double BoxCornerRadius = 6;
  private const double FontSize = 14;
  private const double BorderThickness = 1;
  private const double SelectedBorderThickness = 3;
  private const double DragThreshold = 4;
  private const int DoubleClickCount = 2;

  private static readonly IBrush BoxFill = new SolidColorBrush(Color.FromRgb(0xE8, 0xF0, 0xFA));
  private static readonly IBrush BoxBorder = new SolidColorBrush(Color.FromRgb(0x4A, 0x6F, 0x9C));
  private static readonly IBrush SelectedBorder = new SolidColorBrush(Color.FromRgb(0xE0, 0x7A, 0x1F));
  private static readonly IBrush TextColor = new SolidColorBrush(Color.FromRgb(0x1C, 0x2A, 0x3A));

  private readonly ConditionalWeakTable<MapLevelViewModel, LevelScreenState> levelStates =
    new ConditionalWeakTable<MapLevelViewModel, LevelScreenState>();

  private LevelScreenState current = new LevelScreenState();
  private MapLevelViewModel? watchedLevel;
  private bool arePlacementsStale;
  private PointerDrag drag = PointerDrag.None;
  private Point dragStartPosition;
  private Point lastPointerPosition;
  private Point draggedBoxStartTopLeft;

  static MapCanvas()
  {
    FocusableProperty.OverrideDefaultValue<MapCanvas>(true);
  }

  private enum PointerDrag
  {
    None,
    Panning,
    MovingBox,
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
  /// The selected box on the level shown, if any. Clicking a box selects it.
  /// </summary>
  public MapBoxViewModel? SelectedBox
  {
    get => Level?.SelectedBox;
    private set
    {
      if (Level is not null)
      {
        Level.SelectedBox = value;
      }
    }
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
  /// How far the level shown is zoomed and panned. Turns map points into screen points and back.
  /// </summary>
  public MapViewport Viewport => current.Viewport;

  /// <inheritdoc />
  public override void Render(DrawingContext context)
  {
    // A transparent fill lets empty space take pointer input.
    context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));

    using DrawingContext.PushedState transform = context.PushTransform(Viewport.Transform);
    foreach (MapBoxViewModel box in CurrentBoxes())
    {
      if (!LaidOutBoxes.TryGetValue(box.Key, out Rect bounds))
      {
        continue;
      }

      DrawBox(context, box, bounds);
    }
  }

  /// <inheritdoc />
  protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
  {
    base.OnPropertyChanged(change);

    if (change.Property != LevelProperty)
    {
      return;
    }

    current = StateOf(Level);
    if (IsGoingDown(change.GetOldValue<MapLevelViewModel?>(), Level))
    {
      current.Viewport.Reset();
    }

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
    Point pressedAt = MapPointOf(args);
    MapBoxViewModel? pressedBox = BoxAt(pressedAt);
    SelectedBox = pressedBox;

    PointerPointProperties buttons = args.GetCurrentPoint(this).Properties;
    if (buttons.IsRightButtonPressed)
    {
      OpenMenu(pressedAt, pressedBox);
      return;
    }

    current.Placements.ForgetRightClickSpot();
    if (!buttons.IsLeftButtonPressed)
    {
      return;
    }

    if (args.ClickCount == DoubleClickCount && pressedBox is not null)
    {
      OpenBox(pressedBox);
      return;
    }

    StartDrag(args, pressedBox);
  }

  /// <inheritdoc />
  protected override void OnPointerMoved(PointerEventArgs args)
  {
    base.OnPointerMoved(args);

    Point pointerPosition = args.GetPosition(this);
    if (drag == PointerDrag.Panning)
    {
      Viewport.PanBy(pointerPosition - lastPointerPosition);
      InvalidateVisual();
    }

    if (drag == PointerDrag.MovingBox)
    {
      MoveDraggedBox(pointerPosition);
    }

    lastPointerPosition = pointerPosition;
  }

  /// <inheritdoc />
  protected override void OnPointerWheelChanged(PointerWheelEventArgs args)
  {
    base.OnPointerWheelChanged(args);

    Point pointerPosition = args.GetPosition(this);
    Viewport.ZoomAt(pointerPosition, args.Delta.Y);
    InvalidateVisual();
    args.Handled = true;
  }

  /// <inheritdoc />
  protected override void OnPointerReleased(PointerReleasedEventArgs args)
  {
    base.OnPointerReleased(args);

    drag = PointerDrag.None;
    args.Pointer.Capture(null);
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
    if (pressedBox is not null)
    {
      BoxMenu?.Open(this);
      return;
    }

    if (MapMenu is null)
    {
      return;
    }

    current.Placements.PlaceNextNewAt(pressedAt);
    MapMenu.Open(this);
  }

  private void OpenBox(MapBoxViewModel box)
  {
    if (BoxOpenCommand is null || !BoxOpenCommand.CanExecute(box))
    {
      return;
    }

    BoxOpenCommand.Execute(box);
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

    drag = PointerDrag.MovingBox;
    draggedBoxStartTopLeft = LaidOutBoxes[pressedBox.Key].TopLeft;
  }

  private void MoveDraggedBox(Point pointerPosition)
  {
    Vector screenDistance = pointerPosition - dragStartPosition;
    if (SelectedBox is null || !IsPastDragThreshold(screenDistance))
    {
      return;
    }

    Vector mapDistance = screenDistance / Viewport.Zoom;
    current.Placements.Move(SelectedBox.Key, draggedBoxStartTopLeft + mapDistance);
    InvalidateVisual();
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
    return CurrentBoxes().FirstOrDefault(box => box.Key == key);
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

  private LevelScreenState StateOf(MapLevelViewModel? level)
  {
    if (level is null)
    {
      return new LevelScreenState();
    }

    return levelStates.GetValue(level, _ => new LevelScreenState());
  }

  private void WatchLevel(MapLevelViewModel? level)
  {
    if (watchedLevel is not null)
    {
      watchedLevel.Boxes.CollectionChanged -= OnBoxesChanged;
      watchedLevel.PropertyChanged -= OnLevelPropertyChanged;
    }

    watchedLevel = level;
    if (watchedLevel is not null)
    {
      watchedLevel.Boxes.CollectionChanged += OnBoxesChanged;
      watchedLevel.PropertyChanged += OnLevelPropertyChanged;
    }
  }

  private void OnLevelPropertyChanged(object? sender, PropertyChangedEventArgs args)
  {
    if (args.PropertyName == nameof(MapLevelViewModel.SelectedBox))
    {
      InvalidateVisual();
    }
  }

  // A level rebuilds its box list by clearing and refilling it, so placements catch up
  // once, the next time they're read, rather than on every collection event.
  private void OnBoxesChanged(object? sender, NotifyCollectionChangedEventArgs args) => MarkPlacementsStale();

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
    current.Placements.Sync(boxes);
  }

  private void DrawBox(DrawingContext context, MapBoxViewModel box, Rect bounds)
  {
    bool isSelected = ReferenceEquals(box, SelectedBox);
    IBrush borderBrush = isSelected ? SelectedBorder : BoxBorder;
    double borderThickness = isSelected ? SelectedBorderThickness : BorderThickness;
    Pen border = new Pen(borderBrush, borderThickness);
    context.DrawRectangle(BoxFill, border, bounds, BoxCornerRadius, BoxCornerRadius);

    FormattedText name = new FormattedText(
      box.Name,
      CultureInfo.CurrentUICulture,
      FlowDirection.LeftToRight,
      Typeface.Default,
      FontSize,
      TextColor);

    name.MaxTextWidth = bounds.Width - (2 * BoxCornerRadius);
    name.MaxLineCount = 2;
    name.TextAlignment = TextAlignment.Center;

    Point textOrigin = new Point(
      bounds.X + BoxCornerRadius,
      bounds.Center.Y - (name.Height / 2));

    context.DrawText(name, textOrigin);
  }
}
