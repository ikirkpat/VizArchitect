using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;

namespace VizArchitect.App.Desktop.UiTests;

public class TabTests
{

  [AvaloniaFact]
  public void TabBar_UsesTheDarkTheme()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out _);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;

    // When
    window.UpdateLayout();

    // Then
    Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);
    Assert.Same(TabBarPalette.Dark, bar.Palette);
  }

  [AvaloniaFact]
  public void CtrlDoubleClickOnBox_OpensFrontTabNamedAfterIt()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    viewModel.Map!.Level.Select(MapWindowDriver.BillingId.Value);
    RawInputModifiers commandKey = MapWindowDriver.CommandKey();

    // When
    MapWindowDriver.DoubleClickBox(window, canvas, MapWindowDriver.OrdersId.Value, commandKey);

    // Then
    MapTabsViewModel tabs = viewModel.Map.Tabs;
    Assert.Equal(new[] { MapWindowDriver.ShopName, MapWindowDriver.OrdersId.Value }, tabs.Tabs.Select(tab => tab.Name));
    Assert.Same(tabs.Tabs[1], tabs.Active);
    Assert.IsType<ComponentLevelViewModel>(canvas.Level);
    string? firstTabSelection = tabs.Tabs[0].Current?.SelectedKey;
    Assert.Equal(MapWindowDriver.BillingId.Value, firstTabSelection);
    MapTabBar tabBar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    Assert.Equal(2, tabBar.TabCount);
  }

  [AvaloniaFact]
  public void MiddleClickOnBox_OpensBackgroundTab()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);

    // When
    Point center = MapWindowDriver.BoxCenter(window, canvas, MapWindowDriver.OrdersId.Value);
    window.MouseDown(center, MouseButton.Middle);
    window.MouseUp(center, MouseButton.Middle);
    Dispatcher.UIThread.RunJobs();

    // Then
    MapTabsViewModel tabs = viewModel.Map!.Tabs;
    Assert.Equal(new[] { MapWindowDriver.ShopName, MapWindowDriver.OrdersId.Value }, tabs.Tabs.Select(tab => tab.Name));
    Assert.Same(tabs.Tabs[0], tabs.Active);
    Assert.IsType<SystemLevelViewModel>(canvas.Level);
  }

  [AvaloniaFact]
  public void CtrlT_WithOneBoxSelected_OpensItInFrontTab()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Level.Select(MapWindowDriver.OrdersId.Value);
    RawInputModifiers commandKey = MapWindowDriver.CommandKey();

    // When
    window.KeyPress(Key.T, commandKey, PhysicalKey.T, "t");
    Dispatcher.UIThread.RunJobs();

    // Then
    MapTabsViewModel tabs = viewModel.Map.Tabs;
    Assert.Equal(2, tabs.Tabs.Count);
    Assert.Same(tabs.Tabs[1], tabs.Active);
    Assert.IsType<ComponentLevelViewModel>(viewModel.Map.Level);
  }

  [AvaloniaFact]
  public void CtrlT_WithNothingSelected_OpensCurrentPlace()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Level.Selection.Clear();
    RawInputModifiers commandKey = MapWindowDriver.CommandKey();

    // When
    window.KeyPress(Key.T, commandKey, PhysicalKey.T, "t");
    Dispatcher.UIThread.RunJobs();

    // Then
    MapTabsViewModel tabs = viewModel.Map.Tabs;
    Assert.Equal(new[] { MapWindowDriver.ShopName, MapWindowDriver.ShopName }, tabs.Tabs.Select(tab => tab.Name));
    Assert.Same(tabs.Tabs[1], tabs.Active);
  }

  [AvaloniaFact]
  public void PlusButton_OpensCurrentPlace()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Level.Select(MapWindowDriver.OrdersId.Value);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;

    // When
    Point plusCenter = bar.PlusBounds.Center;
    ClickOn(window, bar, plusCenter);

    // Then
    MapTabsViewModel tabs = viewModel.Map.Tabs;
    Assert.Equal(new[] { MapWindowDriver.ShopName, MapWindowDriver.ShopName }, tabs.Tabs.Select(tab => tab.Name));
    Assert.IsType<SystemLevelViewModel>(viewModel.Map.Level);
  }

  [AvaloniaFact]
  public void ClickTab_ShowsIt()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapPlace ordersPlace = MapPlace.ForComponent(MapWindowDriver.OrdersId);
    viewModel.Map!.Navigator.Open(ordersPlace, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();

    // When
    Point secondTab = bar.TabBounds(1).Center;
    ClickOn(window, bar, secondTab);

    // Then
    Assert.Same(viewModel.Map.Tabs.Tabs[1], viewModel.Map.Tabs.Active);
    Assert.IsType<ComponentLevelViewModel>(viewModel.Map.Level);
  }

  [AvaloniaFact]
  public void OpeningNodeOpenInAnotherTab_SwitchesToIt()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    MapPlace ordersPlace = MapPlace.ForComponent(MapWindowDriver.OrdersId);
    viewModel.Map!.Navigator.Open(ordersPlace, OpenWay.NewTabBehind);
    window.UpdateLayout();
    RawInputModifiers commandKey = MapWindowDriver.CommandKey();

    // When
    MapWindowDriver.DoubleClickBox(window, canvas, MapWindowDriver.OrdersId.Value, commandKey);

    // Then
    MapTabsViewModel tabs = viewModel.Map.Tabs;
    Assert.Equal(2, tabs.Tabs.Count);
    Assert.Same(tabs.Tabs[1], tabs.Active);
  }

  [AvaloniaFact]
  public void CtrlW_ClosesActiveTab()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel first = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabInFront);
    RawInputModifiers commandKey = MapWindowDriver.CommandKey();

    // When
    window.KeyPress(Key.W, commandKey, PhysicalKey.W, "w");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Same(first, Assert.Single(viewModel.Map.Tabs.Tabs));
    Assert.IsType<SystemLevelViewModel>(viewModel.Map.Level);
  }

  [AvaloniaFact]
  public void CtrlF4_ClosesActiveTab()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel first = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabInFront);

    // When
    window.KeyPress(Key.F4, RawInputModifiers.Control, PhysicalKey.F4, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Same(first, Assert.Single(viewModel.Map.Tabs.Tabs));
  }

  [AvaloniaFact]
  public void MiddleClickTab_ClosesIt()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel first = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point tab = TabCenter(window, bar, 1);

    // When
    window.MouseDown(tab, MouseButton.Middle);
    window.MouseUp(tab, MouseButton.Middle);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Same(first, Assert.Single(viewModel.Map.Tabs.Tabs));
  }

  [AvaloniaFact]
  public void ClickClose_ClosesThatTab()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel first = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();

    // When
    Point closeCenter = bar.CloseBounds(1).Center;
    ClickOn(window, bar, closeCenter);

    // Then
    Assert.Same(first, Assert.Single(viewModel.Map.Tabs.Tabs));
    Assert.Same(first, viewModel.Map.Tabs.Active);
  }

  [AvaloniaFact]
  public void TabMenu_CloseOtherTabs()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabViewModel world = viewModel.Map.Tabs.Tabs[1];
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    OpenTabMenu(window, bar, 1);
    List<MenuItem> items = bar.TabMenu!.Items.OfType<MenuItem>().ToList();
    MenuItem closeOthers = items.Single(item => Equals(item.Header, WindowText.CloseOtherTabs));

    // When
    closeOthers.Command!.Execute(closeOthers.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(new object?[] { WindowText.CloseTab, WindowText.CloseOtherTabs, MapText.SplitToNewWindow }, items.Select(item => item.Header));
    Assert.Same(world, Assert.Single(viewModel.Map.Tabs.Tabs));
    Assert.IsType<WorldLevelViewModel>(viewModel.Map.Level);
  }

  [AvaloniaFact]
  public void DragTabAlongBar_Reorders()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel first = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapPlace ordersPlace = MapPlace.ForComponent(MapWindowDriver.OrdersId);
    viewModel.Map.Navigator.Open(ordersPlace, OpenWay.NewTabBehind);
    List<MapTabViewModel> before = viewModel.Map.Tabs.Tabs.ToList();
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point start = TabCenter(window, bar, 0);
    Rect lastTab = bar.TabBounds(2);
    Point nearLastTabEnd = new Point(lastTab.Right - 4, lastTab.Center.Y);
    Point end = bar.TranslatePoint(nearLastTabEnd, window)!.Value;
    Point pastDragStart = start + new Vector(20, 0);

    // When
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(pastDragStart, RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(new[] { before[1], before[2], first }, viewModel.Map.Tabs.Tabs);
    Assert.Same(first, viewModel.Map.Tabs.Active);
  }

  [AvaloniaFact]
  public void TabMenu_SplitToNewWindow_MovesTabToNewWindow()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    OpenTabMenu(window, bar, 1);
    MenuItem split = bar.TabMenu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, MapText.SplitToNewWindow));

    // When
    split.Command!.Execute(split.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Single(viewModel.Map.Tabs.Tabs);
    MainWindow opened = Assert.Single(window.OpenedWindows);
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    Assert.IsType<WorldLevelViewModel>(openedViewModel.Map!.Level);
  }

  [AvaloniaFact]
  public void DragOffBarPastThreshold_DetachesIntoNewWindow()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel kept = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point start = TabCenter(window, bar, 1);
    Point offBar = start + new Vector(0, 120);
    Point pastDragStart = start + new Vector(0, 10);

    // When
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(pastDragStart, RawInputModifiers.LeftMouseButton);
    window.MouseMove(offBar, RawInputModifiers.LeftMouseButton);
    window.MouseUp(offBar, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Same(kept, Assert.Single(viewModel.Map.Tabs.Tabs));
    MainWindow opened = Assert.Single(window.OpenedWindows);
    Assert.True(opened.IsVisible);
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    Assert.IsType<WorldLevelViewModel>(openedViewModel.Map!.Level);
  }

  [AvaloniaFact]
  public void DragOffBarAndBack_JoinsTheBarAgain()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point start = TabCenter(window, bar, 1);
    Rect firstTab = bar.TabBounds(0);
    Point barStart = new Point(4, firstTab.Center.Y);
    Point backOnBar = bar.TranslatePoint(barStart, window)!.Value;
    Point pastDragStart = start + new Vector(0, 10);
    Point offBar = start + new Vector(0, 120);

    // When
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(pastDragStart, RawInputModifiers.LeftMouseButton);
    window.MouseMove(offBar, RawInputModifiers.LeftMouseButton);
    window.MouseMove(backOnBar, RawInputModifiers.LeftMouseButton);
    window.MouseUp(backOnBar, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Empty(window.OpenedWindows);
    Assert.Equal(2, viewModel.Map.Tabs.Tabs.Count);
    Assert.IsType<WorldLevelViewModel>(viewModel.Map.Level);
    Assert.Same(viewModel.Map.Tabs.Active, viewModel.Map.Tabs.Tabs[0]);
  }

  [AvaloniaFact]
  public void DragOffBar_PrimarysLastTab_StaysOnTheBar()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel only = viewModel.Map!.Tabs.Active;
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point start = TabCenter(window, bar, 0);
    Point offBar = start + new Vector(0, 120);
    Point pastDragStart = start + new Vector(0, 10);

    // When
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(pastDragStart, RawInputModifiers.LeftMouseButton);
    window.MouseMove(offBar, RawInputModifiers.LeftMouseButton);
    window.MouseUp(offBar, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Empty(window.OpenedWindows);
    Assert.Same(only, Assert.Single(viewModel.Map.Tabs.Tabs));
  }

  private static Point TabCenter(MainWindow window, MapTabBar bar, int index)
  {
    Point tabCenter = bar.TabBounds(index).Center;
    return bar.TranslatePoint(tabCenter, window)!.Value;
  }

  // Right-clicks a tab, which opens the tab menu on it.
  private static void OpenTabMenu(MainWindow window, MapTabBar bar, int index)
  {
    Point tab = TabCenter(window, bar, index);
    window.MouseDown(tab, MouseButton.Right);
    window.MouseUp(tab, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static void ClickOn(MainWindow window, Control control, Point controlPoint)
  {
    Point windowPoint = control.TranslatePoint(controlPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }
}
