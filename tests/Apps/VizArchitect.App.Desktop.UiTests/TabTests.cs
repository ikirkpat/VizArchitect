using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class TabTests
{
  [AvaloniaFact]
  public void CtrlDoubleClickOnBox_OpensFrontTabNamedAfterIt()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = CanvasOf(window);
    viewModel.Map!.Level.Select("billing");

    // When
    DoubleClickBox(window, canvas, "orders", CommandKey());

    // Then
    MapTabsViewModel tabs = viewModel.Map.Tabs;
    Assert.Equal(new[] { "Shop", "orders" }, tabs.Tabs.Select(tab => tab.Name));
    Assert.Same(tabs.Tabs[1], tabs.Active);
    Assert.IsType<ComponentLevelViewModel>(canvas.Level);
    Assert.Equal(new[] { "billing" }, tabs.Tabs[0].Current?.SelectedKey is string key ? new[] { key } : Array.Empty<string>());
    Assert.Equal(2, window.FindControl<MapTabBar>(MainWindow.TabBarName)!.TabCount);
  }

  [AvaloniaFact]
  public void MiddleClickOnBox_OpensBackgroundTab()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = CanvasOf(window);

    // When
    Point center = BoxCenter(window, canvas, "orders");
    window.MouseDown(center, MouseButton.Middle);
    window.MouseUp(center, MouseButton.Middle);
    Dispatcher.UIThread.RunJobs();

    // Then
    MapTabsViewModel tabs = viewModel.Map!.Tabs;
    Assert.Equal(new[] { "Shop", "orders" }, tabs.Tabs.Select(tab => tab.Name));
    Assert.Same(tabs.Tabs[0], tabs.Active);
    Assert.IsType<SystemLevelViewModel>(canvas.Level);
  }

  [AvaloniaFact]
  public void CtrlT_WithOneBoxSelected_OpensItInFrontTab()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Level.Select("orders");

    // When
    window.KeyPress(Key.T, CommandKey(), PhysicalKey.T, "t");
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Level.Selection.Clear();

    // When
    window.KeyPress(Key.T, CommandKey(), PhysicalKey.T, "t");
    Dispatcher.UIThread.RunJobs();

    // Then
    MapTabsViewModel tabs = viewModel.Map.Tabs;
    Assert.Equal(new[] { "Shop", "Shop" }, tabs.Tabs.Select(tab => tab.Name));
    Assert.Same(tabs.Tabs[1], tabs.Active);
  }

  [AvaloniaFact]
  public void PlusButton_OpensCurrentPlace()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Level.Select("orders");
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;

    // When
    ClickOn(window, bar, bar.PlusBounds.Center);

    // Then
    MapTabsViewModel tabs = viewModel.Map.Tabs;
    Assert.Equal(new[] { "Shop", "Shop" }, tabs.Tabs.Select(tab => tab.Name));
    Assert.IsType<SystemLevelViewModel>(viewModel.Map.Level);
  }

  [AvaloniaFact]
  public void ClickTab_ShowsIt()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Navigator.Open(MapPlace.ForComponent(Domain.Common.ItemId.Parse("orders")), OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();

    // When
    ClickOn(window, bar, bar.TabBounds(1).Center);

    // Then
    Assert.Same(viewModel.Map.Tabs.Tabs[1], viewModel.Map.Tabs.Active);
    Assert.IsType<ComponentLevelViewModel>(viewModel.Map.Level);
  }

  [AvaloniaFact]
  public void OpeningNodeOpenInAnotherTab_SwitchesToIt()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = CanvasOf(window);
    viewModel.Map!.Navigator.Open(MapPlace.ForComponent(Domain.Common.ItemId.Parse("orders")), OpenWay.NewTabBehind);
    window.UpdateLayout();

    // When
    DoubleClickBox(window, canvas, "orders", CommandKey());

    // Then
    MapTabsViewModel tabs = viewModel.Map.Tabs;
    Assert.Equal(2, tabs.Tabs.Count);
    Assert.Same(tabs.Tabs[1], tabs.Active);
  }

  [AvaloniaFact]
  public void CtrlW_ClosesActiveTab()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel first = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabInFront);

    // When
    window.KeyPress(Key.W, CommandKey(), PhysicalKey.W, "w");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Same(first, Assert.Single(viewModel.Map.Tabs.Tabs));
    Assert.IsType<SystemLevelViewModel>(viewModel.Map.Level);
  }

  [AvaloniaFact]
  public void CtrlF4_ClosesActiveTab()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel first = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point tab = bar.TranslatePoint(bar.TabBounds(1).Center, window)!.Value;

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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel first = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();

    // When
    ClickOn(window, bar, bar.CloseBounds(1).Center);

    // Then
    Assert.Same(first, Assert.Single(viewModel.Map.Tabs.Tabs));
    Assert.Same(first, viewModel.Map.Tabs.Active);
  }

  [AvaloniaFact]
  public void TabMenu_CloseOtherTabs()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabViewModel world = viewModel.Map.Tabs.Tabs[1];
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point tab = bar.TranslatePoint(bar.TabBounds(1).Center, window)!.Value;
    window.MouseDown(tab, MouseButton.Right);
    window.MouseUp(tab, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel first = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    viewModel.Map.Navigator.Open(MapPlace.ForComponent(ItemId.Parse("orders")), OpenWay.NewTabBehind);
    List<MapTabViewModel> before = viewModel.Map.Tabs.Tabs.ToList();
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point start = bar.TranslatePoint(bar.TabBounds(0).Center, window)!.Value;
    Point end = bar.TranslatePoint(new Point(bar.TabBounds(2).Right - 4, bar.TabBounds(2).Center.Y), window)!.Value;

    // When
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + new Vector(20, 0), RawInputModifiers.LeftMouseButton);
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point tab = bar.TranslatePoint(bar.TabBounds(1).Center, window)!.Value;
    window.MouseDown(tab, MouseButton.Right);
    window.MouseUp(tab, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
    MenuItem split = bar.TabMenu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, MapText.SplitToNewWindow));

    // When
    split.Command!.Execute(split.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Single(viewModel.Map.Tabs.Tabs);
    MainWindow opened = Assert.Single(window.OpenedWindows);
    Assert.IsType<WorldLevelViewModel>(((MainWindowViewModel)opened.DataContext!).Map!.Level);
  }

  [AvaloniaFact]
  public void DragOffBarPastThreshold_DetachesIntoNewWindow()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel kept = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point start = bar.TranslatePoint(bar.TabBounds(1).Center, window)!.Value;
    Point offBar = start + new Vector(0, 120);

    // When
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + new Vector(0, 10), RawInputModifiers.LeftMouseButton);
    window.MouseMove(offBar, RawInputModifiers.LeftMouseButton);
    window.MouseUp(offBar, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Same(kept, Assert.Single(viewModel.Map.Tabs.Tabs));
    MainWindow opened = Assert.Single(window.OpenedWindows);
    Assert.True(opened.IsVisible);
    Assert.IsType<WorldLevelViewModel>(((MainWindowViewModel)opened.DataContext!).Map!.Level);
  }

  [AvaloniaFact]
  public void DragOffBarAndBack_JoinsTheBarAgain()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point start = bar.TranslatePoint(bar.TabBounds(1).Center, window)!.Value;
    Point backOnBar = bar.TranslatePoint(new Point(4, bar.TabBounds(0).Center.Y), window)!.Value;

    // When
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + new Vector(0, 10), RawInputModifiers.LeftMouseButton);
    window.MouseMove(start + new Vector(0, 120), RawInputModifiers.LeftMouseButton);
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapTabViewModel only = viewModel.Map!.Tabs.Active;
    MapTabBar bar = window.FindControl<MapTabBar>(MainWindow.TabBarName)!;
    window.UpdateLayout();
    Point start = bar.TranslatePoint(bar.TabBounds(0).Center, window)!.Value;
    Point offBar = start + new Vector(0, 120);

    // When
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + new Vector(0, 10), RawInputModifiers.LeftMouseButton);
    window.MouseMove(offBar, RawInputModifiers.LeftMouseButton);
    window.MouseUp(offBar, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Empty(window.OpenedWindows);
    Assert.Same(only, Assert.Single(viewModel.Map.Tabs.Tabs));
  }

  private static MainWindow ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
    viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    foreach (string componentId in new[] { "orders", "billing" })
    {
      dialogs.AnswerDialog(dialogViewModel =>
      {
        ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
        dialog.IdText = componentId;
        dialog.Name = componentId;
        return dialog.Confirm();
      });
      ((SystemLevelViewModel)viewModel.Map!.Level).AddComponentCommand.Execute(null);
      Dispatcher.UIThread.RunJobs();
    }

    window.UpdateLayout();
    return window;
  }

  private static RawInputModifiers CommandKey()
  {
    KeyModifiers commandModifiers = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
    return commandModifiers == KeyModifiers.Meta ? RawInputModifiers.Meta : RawInputModifiers.Control;
  }

  private static Point BoxCenter(MainWindow window, MapCanvas canvas, string key)
  {
    Point canvasPoint = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[key].Center);
    return canvas.TranslatePoint(canvasPoint, window)!.Value;
  }

  private static void DoubleClickBox(MainWindow window, MapCanvas canvas, string key, RawInputModifiers modifiers)
  {
    Point center = BoxCenter(window, canvas, key);
    window.MouseDown(center, MouseButton.Left, modifiers);
    window.MouseUp(center, MouseButton.Left, modifiers);
    window.MouseDown(center, MouseButton.Left, modifiers);
    window.MouseUp(center, MouseButton.Left, modifiers);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static void ClickOn(MainWindow window, Control control, Point controlPoint)
  {
    Point windowPoint = control.TranslatePoint(controlPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }
}
