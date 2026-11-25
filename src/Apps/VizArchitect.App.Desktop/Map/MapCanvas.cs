using System.Collections.Specialized;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Draws the map's boxes itself, at the spots <see cref="BoxPlacements"/> keeps and through a
/// <see cref="MapViewport"/>. Turns pointer input into selecting, panning, zooming and moving
/// boxes. Drawing every box in one control keeps large maps fast.
/// </summary>
public sealed class MapCanvas : Control
{
  /// <summary>The boxes to draw.</summary>
  public static readonly StyledProperty<IEnumerable<ComponentBoxViewModel>?> BoxesProperty =
    AvaloniaProperty.Register<MapCanvas, IEnumerable<ComponentBoxViewModel>?>(nameof(Boxes));

  /// <summary>The selected box, if any. Clicking a box selects it.</summary>
  public static readonly StyledProperty<ComponentBoxViewModel?> SelectedBoxProperty =
    AvaloniaProperty.Register<MapCanvas, ComponentBoxViewModel?>(
      nameof(SelectedBox),
      defaultBindingMode: BindingMode.TwoWay);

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

  private static readonly IBrush BoxFill = new SolidColorBrush(Color.FromRgb(0xE8, 0xF0, 0xFA));
  private static readonly IBrush BoxBorder = new SolidColorBrush(Color.FromRgb(0x4A, 0x6F, 0x9C));
  private static readonly IBrush SelectedBorder = new SolidColorBrush(Color.FromRgb(0xE0, 0x7A, 0x1F));
  private static readonly IBrush TextColor = new SolidColorBrush(Color.FromRgb(0x1C, 0x2A, 0x3A));

  private readonly BoxPlacements placements = new BoxPlacements();
  private INotifyCollectionChanged? watchedBoxes;
  private bool arePlacementsStale;
  private PointerDrag drag = PointerDrag.None;
  private Point dragStartPosition;
  private Point lastPointerPosition;
  private Point draggedBoxStartTopLeft;

  static MapCanvas()
  {
    AffectsRender<MapCanvas>(SelectedBoxProperty);
    FocusableProperty.OverrideDefaultValue<MapCanvas>(true);
  }

  private enum PointerDrag
  {
    None,
    Panning,
    MovingBox,
  }

  /// <summary>
  /// The boxes to draw.
  /// </summary>
  public IEnumerable<ComponentBoxViewModel>? Boxes
  {
    get => GetValue(BoxesProperty);
    set => SetValue(BoxesProperty, value);
  }

  /// <summary>
  /// The selected box, if any.
  /// </summary>
  public ComponentBoxViewModel? SelectedBox
  {
    get => GetValue(SelectedBoxProperty);
    set => SetValue(SelectedBoxProperty, value);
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
  /// Where each box is, in map units, keyed by the box's key.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> LaidOutBoxes
  {
    get
    {
      SyncPlacements();
      return placements.All;
    }
  }

  /// <summary>
  /// How far the map is zoomed and panned. Turns map points into screen points and back.
  /// </summary>
  public MapViewport Viewport { get; } = new MapViewport();

  /// <inheritdoc />
  public override void Render(DrawingContext context)
  {
    // A transparent fill lets empty space take pointer input.
    context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));

    using DrawingContext.PushedState transform = context.PushTransform(Viewport.Transform);
    foreach (ComponentBoxViewModel box in CurrentBoxes())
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

    if (change.Property != BoxesProperty)
    {
      return;
    }

    Viewport.Reset();
    placements.Clear();
    WatchBoxes(Boxes as INotifyCollectionChanged);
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
    ComponentBoxViewModel? pressedBox = BoxAt(pressedAt);
    SelectedBox = pressedBox;

    PointerPointProperties buttons = args.GetCurrentPoint(this).Properties;
    if (buttons.IsRightButtonPressed)
    {
      OpenMenu(pressedAt, pressedBox);
      return;
    }

    placements.ForgetRightClickSpot();
    if (buttons.IsLeftButtonPressed)
    {
      StartDrag(args, pressedBox);
    }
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

  private void OpenMenu(Point pressedAt, ComponentBoxViewModel? pressedBox)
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

    placements.PlaceNextNewAt(pressedAt);
    MapMenu.Open(this);
  }

  private void StartDrag(PointerPressedEventArgs args, ComponentBoxViewModel? pressedBox)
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
    placements.Move(SelectedBox.Key, draggedBoxStartTopLeft + mapDistance);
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

  private ComponentBoxViewModel? BoxAt(Point mapPoint)
  {
    SyncPlacements();
    string? key = placements.BoxAt(mapPoint);
    return CurrentBoxes().FirstOrDefault(box => box.Key == key);
  }

  private IEnumerable<ComponentBoxViewModel> CurrentBoxes() => Boxes ?? Enumerable.Empty<ComponentBoxViewModel>();

  private void WatchBoxes(INotifyCollectionChanged? boxes)
  {
    if (watchedBoxes is not null)
    {
      watchedBoxes.CollectionChanged -= OnBoxesChanged;
    }

    watchedBoxes = boxes;
    if (watchedBoxes is not null)
    {
      watchedBoxes.CollectionChanged += OnBoxesChanged;
    }
  }

  // The map view model rebuilds the box list by clearing and refilling it, so placements catch up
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
    List<ComponentBoxViewModel> boxes = CurrentBoxes().ToList();
    placements.Sync(boxes);
  }

  private void DrawBox(DrawingContext context, ComponentBoxViewModel box, Rect bounds)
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
