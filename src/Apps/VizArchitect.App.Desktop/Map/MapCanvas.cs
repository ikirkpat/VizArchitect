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
/// Draws the map's boxes itself, placed by <see cref="BoxLayout"/>, and selects a box when it's
/// clicked. Drawing every box in one control keeps large maps fast.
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

  private const double MapMargin = 24;
  private const double BoxCornerRadius = 6;
  private const double FontSize = 14;
  private const double BorderThickness = 1;
  private const double SelectedBorderThickness = 3;
  private static readonly Size BoxSize = new Size(180, 64);

  private static readonly IBrush BoxFill = new SolidColorBrush(Color.FromRgb(0xE8, 0xF0, 0xFA));
  private static readonly IBrush BoxBorder = new SolidColorBrush(Color.FromRgb(0x4A, 0x6F, 0x9C));
  private static readonly IBrush SelectedBorder = new SolidColorBrush(Color.FromRgb(0xE0, 0x7A, 0x1F));
  private static readonly IBrush TextColor = new SolidColorBrush(Color.FromRgb(0x1C, 0x2A, 0x3A));

  private readonly BoxLayout boxLayout = new BoxLayout();
  private Dictionary<string, Rect> laidOutBoxes = new Dictionary<string, Rect>();
  private INotifyCollectionChanged? watchedBoxes;

  static MapCanvas()
  {
    AffectsRender<MapCanvas>(SelectedBoxProperty);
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
  /// Where each box was drawn, in this control's coordinates, keyed by the box's key.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> LaidOutBoxes => laidOutBoxes;

  /// <inheritdoc />
  public override void Render(DrawingContext context)
  {
    foreach (ComponentBoxViewModel box in Boxes ?? Enumerable.Empty<ComponentBoxViewModel>())
    {
      if (!laidOutBoxes.TryGetValue(box.Key, out Rect bounds))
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

    WatchBoxes(Boxes as INotifyCollectionChanged);
    LayOutBoxes();
  }

  /// <inheritdoc />
  protected override Size MeasureOverride(Size availableSize)
  {
    if (laidOutBoxes.Count == 0)
    {
      return new Size(0, 0);
    }

    double right = laidOutBoxes.Values.Max(bounds => bounds.Right);
    double bottom = laidOutBoxes.Values.Max(bounds => bounds.Bottom);
    return new Size(right + MapMargin, bottom + MapMargin);
  }

  /// <inheritdoc />
  protected override void OnPointerPressed(PointerPressedEventArgs args)
  {
    base.OnPointerPressed(args);

    Point clickedAt = args.GetPosition(this);
    SelectedBox = BoxAt(clickedAt);
  }

  private ComponentBoxViewModel? BoxAt(Point point)
  {
    foreach (ComponentBoxViewModel box in Boxes ?? Enumerable.Empty<ComponentBoxViewModel>())
    {
      bool isHit = laidOutBoxes.TryGetValue(box.Key, out Rect bounds) && bounds.Contains(point);
      if (isHit)
      {
        return box;
      }
    }

    return null;
  }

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

  private void OnBoxesChanged(object? sender, NotifyCollectionChangedEventArgs args) => LayOutBoxes();

  private void LayOutBoxes()
  {
    List<LayoutBox> boxes = (Boxes ?? Enumerable.Empty<ComponentBoxViewModel>())
      .Select(box => new LayoutBox(box.Key, BoxSize))
      .ToList();

    IReadOnlyDictionary<string, Rect> positions = boxLayout.Layout(boxes);
    laidOutBoxes = positions.ToDictionary(
      entry => entry.Key,
      entry => entry.Value.Translate(new Vector(MapMargin, MapMargin)));

    InvalidateMeasure();
    InvalidateVisual();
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
