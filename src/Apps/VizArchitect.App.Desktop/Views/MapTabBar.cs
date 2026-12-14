using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The window's tab bar, drawn as a web browser draws one: each tab with its name and a close
/// button, the shown tab lit, and a + after the last tab. A click shows a tab, the + opens a new
/// one, a tab's close button or a middle-click closes it, and a right-click opens its menu.
/// Dragging a tab along the bar moves it, the other tabs sliding aside; dragging it off the bar
/// hands it to the <see cref="DragCoordinator"/>, which carries it to a window of its own or to
/// another window's bar. Where each part goes is worked out by <see cref="TabStripLayout"/> and
/// <see cref="TabDropSpot"/>.
/// </summary>
public sealed class MapTabBar : Control
{
  /// <summary>The window's tabs.</summary>
  public static readonly StyledProperty<MapTabsViewModel?> TabsProperty =
    AvaloniaProperty.Register<MapTabBar, MapTabsViewModel?>(nameof(Tabs));

  /// <summary>Shows a clicked tab; its parameter is the tab.</summary>
  public static readonly StyledProperty<ICommand?> ActivateCommandProperty =
    AvaloniaProperty.Register<MapTabBar, ICommand?>(nameof(ActivateCommand));

  /// <summary>Opens a new tab, from the + button.</summary>
  public static readonly StyledProperty<ICommand?> NewTabCommandProperty =
    AvaloniaProperty.Register<MapTabBar, ICommand?>(nameof(NewTabCommand));

  /// <summary>Closes a tab; its parameter is the tab.</summary>
  public static readonly StyledProperty<ICommand?> CloseTabCommandProperty =
    AvaloniaProperty.Register<MapTabBar, ICommand?>(nameof(CloseTabCommand));

  /// <summary>Defines the <see cref="SplitTabCommand"/> property.</summary>
  public static readonly StyledProperty<ICommand?> SplitTabCommandProperty =
    AvaloniaProperty.Register<MapTabBar, ICommand?>(nameof(SplitTabCommand));

  /// <summary>Defines the <see cref="CloseOtherTabsCommand"/> property.</summary>
  public static readonly StyledProperty<ICommand?> CloseOtherTabsCommandProperty =
    AvaloniaProperty.Register<MapTabBar, ICommand?>(nameof(CloseOtherTabsCommand));

  private const double FontSize = 12;


  // How far, in device-independent pixels, a pressed tab moves before it's being dragged.
  private const double DragStartDistance = 4;

  private static readonly TimeSpan SlideTick = TimeSpan.FromMilliseconds(16);

  private readonly List<MapTabViewModel> watchedTabs = new List<MapTabViewModel>();
  private readonly TabSlide<MapTabViewModel> slide = new TabSlide<MapTabViewModel>();
  private readonly DispatcherTimer slideTimer;
  private Dictionary<MapTabViewModel, double> drawnLefts = new Dictionary<MapTabViewModel, double>();
  private MapTabViewModel? pressedTab;
  private Point pressPoint;
  private double grabX;
  private double dragX;
  private bool isReordering;
  private bool isDetached;
  private PixelPoint lastScreenPoint;
  private int? gapIndex;

  /// <summary>
  /// Creates an empty tab bar.
  /// </summary>
  public MapTabBar()
  {
    slideTimer = new DispatcherTimer { Interval = SlideTick };
    slideTimer.Tick += OnSlideTick;
    ActualThemeVariantChanged += OnThemeChanged;
  }

  /// <summary>
  /// Carries a tab dragged off this bar to a window of its own or another window's bar; null, as in
  /// a window not yet registered, leaves dragging to reordering along the bar.
  /// </summary>
  public TabDragCoordinator? DragCoordinator { get; set; }

  /// <summary>The window's tabs.</summary>
  public MapTabsViewModel? Tabs
  {
    get => GetValue(TabsProperty);
    set => SetValue(TabsProperty, value);
  }

  /// <summary>Shows a clicked tab; its parameter is the tab.</summary>
  public ICommand? ActivateCommand
  {
    get => GetValue(ActivateCommandProperty);
    set => SetValue(ActivateCommandProperty, value);
  }

  /// <summary>Opens a new tab, from the + button.</summary>
  public ICommand? NewTabCommand
  {
    get => GetValue(NewTabCommandProperty);
    set => SetValue(NewTabCommandProperty, value);
  }

  /// <summary>Closes a tab; its parameter is the tab.</summary>
  public ICommand? CloseTabCommand
  {
    get => GetValue(CloseTabCommandProperty);
    set => SetValue(CloseTabCommandProperty, value);
  }

  /// <summary>
  /// Closes every tab but the one given: a tab menu's Close Other Tabs.
  /// </summary>
  public ICommand? CloseOtherTabsCommand
  {
    get => GetValue(CloseOtherTabsCommandProperty);
    set => SetValue(CloseOtherTabsCommandProperty, value);
  }

  /// <summary>
  /// Moves the tab given to a new window of its own: a tab menu's Split to New Window.
  /// </summary>
  public ICommand? SplitTabCommand
  {
    get => GetValue(SplitTabCommandProperty);
    set => SetValue(SplitTabCommandProperty, value);
  }

  /// <summary>
  /// The colours the bar is drawn in: the set for the window's theme.
  /// </summary>
  public TabBarPalette Palette => TabBarPalette.For(ActualThemeVariant);

  /// <summary>The menu last opened on a tab with a right-click, or null if none has been.</summary>
  public ContextMenu? TabMenu { get; private set; }

  /// <summary>How many tabs the bar draws.</summary>
  public int TabCount => Tabs?.Tabs.Count ?? 0;

  /// <summary>The + button's bounds, in the bar.</summary>
  public Rect PlusBounds => TabStripLayout.PlusRect(TabCount, Bounds.Width);

  /// <summary>
  /// A tab's bounds, in the bar.
  /// </summary>
  public Rect TabBounds(int index)
  {
    IReadOnlyList<Rect> tabRects = TabRects();

    return tabRects[index];
  }

  /// <summary>
  /// A tab's close button's bounds, in the bar.
  /// </summary>
  public Rect CloseBounds(int index) => TabStripLayout.CloseRect(TabBounds(index));

  /// <summary>
  /// The bar's bounds on the screen, in screen pixels.
  /// </summary>
  public PixelRect ScreenBounds()
  {
    PixelPoint topLeft = this.PointToScreen(default);
    Point bottomRightInBar = new Point(Bounds.Width, Bounds.Height);
    PixelPoint bottomRight = this.PointToScreen(bottomRightInBar);
    return new PixelRect(topLeft, bottomRight);
  }

  /// <summary>
  /// Where a tab dropped at a screen point goes on this bar: 0 is before the first tab.
  /// </summary>
  public int DropIndexAt(PixelPoint screenPoint)
  {
    IReadOnlyList<Rect> tabRects = TabRects();
    double x = this.PointToClient(screenPoint).X;
    return TabDropSpot.IndexAt(tabRects, x);
  }

  /// <summary>
  /// Opens a gap where a tab dragged from another window would go, the tabs after it sliding aside.
  /// </summary>
  public void ShowDropGap(PixelPoint screenPoint)
  {
    int index = DropIndexAt(screenPoint);
    if (gapIndex == index)
    {
      return;
    }

    StartSliding();
    gapIndex = index;
    InvalidateVisual();
  }

  /// <summary>
  /// Closes the gap, the dragged tab having gone elsewhere.
  /// </summary>
  public void HideDropGap()
  {
    if (gapIndex is null)
    {
      return;
    }

    StartSliding();
    gapIndex = null;
    InvalidateVisual();
  }

  /// <inheritdoc />
  protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
  {
    base.OnPropertyChanged(change);
    if (change.Property != TabsProperty)
    {
      return;
    }

    if (change.OldValue is MapTabsViewModel oldTabs)
    {
      oldTabs.Tabs.CollectionChanged -= OnTabsChanged;
      oldTabs.PropertyChanged -= OnTabsPropertyChanged;
    }

    if (change.NewValue is MapTabsViewModel newTabs)
    {
      newTabs.Tabs.CollectionChanged += OnTabsChanged;
      newTabs.PropertyChanged += OnTabsPropertyChanged;
    }

    WatchTabs();
    InvalidateVisual();
  }

  /// <inheritdoc />
  protected override Size MeasureOverride(Size availableSize)
  {
    double width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
    return new Size(width, TabStripLayout.Height);
  }

  /// <inheritdoc />
  public override void Render(DrawingContext context)
  {
    base.Render(context);
    TabBarPalette palette = Palette;
    Rect barBounds = new Rect(Bounds.Size);
    context.FillRectangle(palette.BarBrush, barBounds);
    if (Tabs is not MapTabsViewModel tabs)
    {
      return;
    }

    IReadOnlyList<Rect> slots = SlotRects();
    Dictionary<MapTabViewModel, double> spots = Spots();
    drawnLefts = new Dictionary<MapTabViewModel, double>();
    foreach (MapTabViewModel tab in tabs.Tabs.Where(tab => !(isReordering && tab == pressedTab)))
    {
      double left = slideTimer.IsEnabled ? slide.LeftOf(tab, spots[tab]) : spots[tab];
      drawnLefts[tab] = left;
      Rect tabBounds = slots[0].WithX(left);
      bool isActive = tab == tabs.Active;
      DrawTab(context, palette, tab, tabBounds, isActive);
    }

    if (isReordering && pressedTab is not null)
    {
      double room = Bounds.Width - slots[0].Width;
      double maxLeft = Math.Max(0, room);
      double draggedLeft = dragX - grabX;
      double left = Math.Clamp(draggedLeft, 0, maxLeft);
      Rect tabBounds = slots[0].WithX(left);
      bool isActive = pressedTab == tabs.Active;
      DrawTab(context, palette, pressedTab, tabBounds, isActive);
    }

    Rect plus = TabStripLayout.PlusRect(slots.Count, Bounds.Width);
    context.FillRectangle(palette.TabBrush, plus);
    DrawCentered(context, palette, MapText.NewTabGlyph, plus);
  }

  /// <inheritdoc />
  protected override void OnPointerPressed(PointerPressedEventArgs args)
  {
    base.OnPointerPressed(args);
    if (Tabs is not MapTabsViewModel tabs)
    {
      return;
    }

    Point point = args.GetPosition(this);
    PointerPointProperties buttons = args.GetCurrentPoint(this).Properties;
    if (buttons.IsLeftButtonPressed && PlusBounds.Contains(point))
    {
      Run(NewTabCommand, null);
      args.Handled = true;
      return;
    }

    IReadOnlyList<Rect> tabRects = TabRects();
    int? hitIndex = TabStripLayout.TabAt(tabRects, point);
    if (hitIndex is null)
    {
      return;
    }

    int index = hitIndex.Value;

    MapTabViewModel tab = tabs.Tabs[index];
    bool isOnClose = TabStripLayout.CloseRect(tabRects[index]).Contains(point);
    if (buttons.IsMiddleButtonPressed || (buttons.IsLeftButtonPressed && isOnClose))
    {
      Run(CloseTabCommand, tab);
    }
    else if (buttons.IsLeftButtonPressed)
    {
      Run(ActivateCommand, tab);
      pressedTab = tab;
      pressPoint = point;
      grabX = point.X - tabRects[index].Left;
      args.Pointer.Capture(this);
    }
    else if (buttons.IsRightButtonPressed)
    {
      OpenTabMenu(tab);
    }

    args.Handled = true;
  }

  /// <inheritdoc />
  protected override void OnPointerMoved(PointerEventArgs args)
  {
    base.OnPointerMoved(args);
    if (pressedTab is null || Tabs is not MapTabsViewModel tabs)
    {
      return;
    }

    Point point = args.GetPosition(this);
    lastScreenPoint = this.PointToScreen(point);
    if (isDetached)
    {
      DragCoordinator?.DragTo(lastScreenPoint);
      return;
    }

    if (!isReordering && Math.Abs(point.X - pressPoint.X) < DragStartDistance && Math.Abs(point.Y - pressPoint.Y) < DragStartDistance)
    {
      return;
    }

    if (TryDetach(tabs))
    {
      return;
    }

    if (!isReordering)
    {
      StartSliding();
      isReordering = true;
    }

    dragX = point.X;
    InvalidateVisual();
  }

  /// <inheritdoc />
  protected override void OnPointerReleased(PointerReleasedEventArgs args)
  {
    base.OnPointerReleased(args);
    if (pressedTab is not MapTabViewModel tab)
    {
      return;
    }

    Point releasePoint = args.GetPosition(this);
    lastScreenPoint = this.PointToScreen(releasePoint);
    if (isDetached)
    {
      DragCoordinator?.Drop(lastScreenPoint);
    }
    else if (isReordering)
    {
      IReadOnlyList<Rect> tabRects = TabRects();
      int dropIndex = TabDropSpot.IndexAt(tabRects, dragX);
      StartSliding();
      Tabs?.Move(tab, dropIndex);
    }

    EndDrag();
    args.Pointer.Capture(null);
  }

  /// <inheritdoc />
  protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs args)
  {
    base.OnPointerCaptureLost(args);
    if (pressedTab is null)
    {
      return;
    }

    if (isDetached)
    {
      DragCoordinator?.Drop(lastScreenPoint);
    }

    StartSliding();
    EndDrag();
  }

  // Past the detach distance, the tab comes off the bar, unless it's the primary window's last.
  private bool TryDetach(MapTabsViewModel tabs)
  {
    if (DragCoordinator is null)
    {
      return false;
    }

    PixelRect barBounds = ScreenBounds();
    bool canTakeOut = tabs.CanTakeOut(pressedTab!);
    bool isFarEnough = TabDetachRule.IsDetached(lastScreenPoint, barBounds, Scaling);
    if (!canTakeOut || !isFarEnough)
    {
      return false;
    }

    StartSliding();
    isReordering = false;
    PixelPoint grab = GrabInWindow();
    isDetached = DragCoordinator.Detach(this, pressedTab!, lastScreenPoint, grab);
    InvalidateVisual();
    return isDetached;
  }

  private void EndDrag()
  {
    pressedTab = null;
    isReordering = false;
    isDetached = false;
    InvalidateVisual();
  }

  private double Scaling => TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;

  // Where in its window the pointer holds the tab, in screen pixels, so a window carrying the tab
  // keeps it under the pointer. A carried tab is its window's first.
  private PixelPoint GrabInWindow()
  {
    TopLevel window = TopLevel.GetTopLevel(this)!;
    Point origin = this.TranslatePoint(default, window) ?? default;
    int x = (int)((origin.X + grabX) * Scaling);
    int y = (int)((origin.Y + pressPoint.Y) * Scaling);
    return new PixelPoint(x, y);
  }

  // Each tab's bounds as the bar would draw them with nothing dragged.
  private IReadOnlyList<Rect> TabRects() => TabStripLayout.TabRects(TabCount, Bounds.Width);

  // The spots tabs are drawn in: one more than there are tabs while a gap is open.
  private IReadOnlyList<Rect> SlotRects()
  {
    int slotCount = TabCount;
    if (gapIndex is not null)
    {
      slotCount = TabCount + 1;
    }

    return TabStripLayout.TabRects(slotCount, Bounds.Width);
  }

  // Each tab's left edge once tabs stop sliding: in the order the bar would have after the drop
  // while a tab is dragged along it, after the gap while one from another window is over it.
  private Dictionary<MapTabViewModel, double> Spots()
  {
    List<MapTabViewModel> order = Tabs?.Tabs.ToList() ?? new List<MapTabViewModel>();
    if (isReordering && pressedTab is not null)
    {
      int from = order.IndexOf(pressedTab);
      IReadOnlyList<Rect> tabRects = TabRects();
      int dropIndex = TabDropSpot.IndexAt(tabRects, dragX);
      order.Remove(pressedTab);
      int insertAt = dropIndex;
      if (dropIndex > from)
      {
        insertAt = dropIndex - 1;
      }

      int clampedIndex = Math.Clamp(insertAt, 0, order.Count);
      order.Insert(clampedIndex, pressedTab);
    }

    IReadOnlyList<Rect> slots = SlotRects();
    Dictionary<MapTabViewModel, double> spots = new Dictionary<MapTabViewModel, double>();
    for (int index = 0; index < order.Count; index++)
    {
      int slot = index;
      if (gapIndex is not null && index >= gapIndex.Value)
      {
        slot = index + 1;
      }

      spots[order[index]] = slots[slot].Left;
    }

    return spots;
  }

  // Tabs ease from where they're drawn now to their new spots, after the change about to be made.
  private void StartSliding()
  {
    if (slideTimer.IsEnabled)
    {
      return;
    }

    slide.Seed(drawnLefts);
    slideTimer.Start();
  }

  private void OnSlideTick(object? sender, EventArgs args)
  {
    Dictionary<MapTabViewModel, double> spots = Spots();
    if (isReordering && pressedTab is not null)
    {
      spots.Remove(pressedTab);
    }

    if (!slide.Advance(spots))
    {
      slideTimer.Stop();
    }

    InvalidateVisual();
  }

  // A tab's menu: Close Tab, Close Other Tabs and Split to New Window, for that tab.
  private void OpenTabMenu(MapTabViewModel tab)
  {
    ContextMenu menu = new ContextMenu();
    menu.Items.Add(new MenuItem { Header = WindowText.CloseTab, Command = CloseTabCommand, CommandParameter = tab });
    menu.Items.Add(new MenuItem { Header = WindowText.CloseOtherTabs, Command = CloseOtherTabsCommand, CommandParameter = tab });
    menu.Items.Add(new MenuItem { Header = MapText.SplitToNewWindow, Command = SplitTabCommand, CommandParameter = tab });
    TabMenu = menu;
    menu.Open(this);
  }

  private static void Run(ICommand? command, object? parameter)
  {
    if (command is null || !command.CanExecute(parameter))
    {
      return;
    }

    command.Execute(parameter);
  }

  private static void DrawTab(DrawingContext context, TabBarPalette palette, MapTabViewModel tab, Rect bounds, bool isActive)
  {
    IBrush fill = palette.TabBrush;
    if (isActive)
    {
      fill = palette.ShownTabBrush;
    }

    context.FillRectangle(fill, bounds);
    context.DrawLine(palette.DividerPen, bounds.TopRight, bounds.BottomRight);

    Rect close = TabStripLayout.CloseRect(bounds);
    double textRoom = close.Left - bounds.Left - (TabStripLayout.Padding * 2);
    double textWidth = Math.Max(0, textRoom);

    FormattedText name = TextOf(tab.Name, palette);
    name.MaxTextWidth = textWidth;
    name.MaxLineCount = 1;
    name.Trimming = TextTrimming.CharacterEllipsis;

    double x = bounds.Left + TabStripLayout.Padding;
    double y = bounds.Center.Y - (name.Height / 2);
    Point textTopLeft = new Point(x, y);
    context.DrawText(name, textTopLeft);

    DrawCentered(context, palette, MapText.CloseTabGlyph, close);
  }

  private static void DrawCentered(DrawingContext context, TabBarPalette palette, string glyph, Rect bounds)
  {
    FormattedText text = TextOf(glyph, palette);
    double left = bounds.Center.X - (text.Width / 2);
    double top = bounds.Center.Y - (text.Height / 2);
    Point topLeft = new Point(left, top);
    context.DrawText(text, topLeft);
  }

  private static FormattedText TextOf(string text, TabBarPalette palette)
  {
    return new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Typeface.Default, FontSize, palette.TextBrush);
  }

  // The window's theme changed: the bar is drawn again in the new theme's colours.
  private void OnThemeChanged(object? sender, EventArgs args) => InvalidateVisual();

  private void OnTabsChanged(object? sender, NotifyCollectionChangedEventArgs args)
  {
    WatchTabs();
    InvalidateVisual();
  }

  private void OnTabsPropertyChanged(object? sender, PropertyChangedEventArgs args) => InvalidateVisual();

  private void OnTabPropertyChanged(object? sender, PropertyChangedEventArgs args) => InvalidateVisual();

  // Follows each tab's name, so a renamed tab is drawn again.
  private void WatchTabs()
  {
    foreach (MapTabViewModel tab in watchedTabs)
    {
      tab.PropertyChanged -= OnTabPropertyChanged;
    }

    watchedTabs.Clear();
    if (Tabs is not MapTabsViewModel tabs)
    {
      return;
    }

    foreach (MapTabViewModel tab in tabs.Tabs)
    {
      tab.PropertyChanged += OnTabPropertyChanged;
      watchedTabs.Add(tab);
    }
  }
}
