using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class MapNavigationTests
{
  [AvaloniaFact]
  public void Map_HasNoScrollBarsAndFillsTheMapArea()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");

    // When
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;

    // Then
    Assert.Empty(canvas.GetVisualAncestors().OfType<ScrollViewer>());
    Assert.Equal(mapView.Bounds.Width, canvas.Bounds.Width);
  }

  [AvaloniaFact]
  public void DragOnEmptySpace_PansTheMapAndClearsTheSelection()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    MapBoxViewModel box = Assert.Single(canvas.Level!.Boxes);
    Point boxTopLeft = canvas.LaidOutBoxes[box.Key].TopLeft;
    Point boxOnScreenBefore = canvas.Viewport.ToScreenPoint(boxTopLeft);
    ClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[box.Key].Center));
    int pendingChangesBefore = ((FakeOpenSystem)viewModel.Map!.OpenSystem).Calls.Count;
    Vector drag = new Vector(50, 0);
    Point emptySpace = new Point(canvas.Bounds.Width - 20, canvas.Bounds.Height - 20);

    // When
    DragFrom(window, canvas, emptySpace, drag);

    // Then
    Point boxOnScreenAfter = canvas.Viewport.ToScreenPoint(boxTopLeft);
    Assert.Equal(boxOnScreenBefore + drag, boxOnScreenAfter);
    Assert.Null(viewModel.Map.Level.Selection.SingleBox);
    Assert.Equal(pendingChangesBefore, ((FakeOpenSystem)viewModel.Map!.OpenSystem).Calls.Count);
  }

  [AvaloniaFact]
  public void MouseWheel_ZoomsAroundThePointer()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    MapBoxViewModel box = Assert.Single(canvas.Level!.Boxes);
    Point boxCenter = canvas.LaidOutBoxes[box.Key].Center;
    Point boxCenterOnScreen = canvas.Viewport.ToScreenPoint(boxCenter);

    // When
    WheelAt(window, canvas, boxCenterOnScreen, 1);

    // Then
    Point boxCenterOnScreenAfter = canvas.Viewport.ToScreenPoint(boxCenter);
    Assert.True(canvas.Viewport.Zoom > 1);
    Assert.Equal(boxCenterOnScreen.X, boxCenterOnScreenAfter.X, 6);
    Assert.Equal(boxCenterOnScreen.Y, boxCenterOnScreenAfter.Y, 6);
  }

  [AvaloniaFact]
  public void Zoom_StaysWhenTheMapChangesAndResetsForAnotherSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    WheelAt(window, canvas, new Point(100, 100), 2);
    double zoomedTo = canvas.Viewport.Zoom;

    // When
    AddComponent(viewModel, dialogs, "billing");
    double zoomAfterTheMapChanged = canvas.Viewport.Zoom;
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);
    StartSystemWithComponents(window, viewModel, dialogs);

    // Then
    Assert.True(zoomedTo > 1);
    Assert.Equal(zoomedTo, zoomAfterTheMapChanged);
    Assert.Equal(1, CanvasOf(window).Viewport.Zoom);
  }

  [AvaloniaFact]
  public void InAComponent_PanZoomAndDragWork()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    ItemId ordersId = ItemId.Parse("orders");
    viewModel.Map!.OpenSystem.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null, null);
    viewModel.Map.OpenComponent(ordersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    Rect apiBefore = canvas.LaidOutBoxes["api"];
    Point emptySpace = new Point(canvas.Bounds.Width - 20, canvas.Bounds.Height - 20);

    // When
    DragFrom(window, canvas, canvas.Viewport.ToScreenPoint(apiBefore.Center), new Vector(60, 0));
    Vector panBefore = canvas.Viewport.Pan;
    DragFrom(window, canvas, emptySpace, new Vector(0, -30));
    WheelAt(window, canvas, new Point(100, 100), 2);

    // Then
    Assert.Equal(apiBefore.X + 60, canvas.LaidOutBoxes["api"].X);
    Assert.NotEqual(panBefore, canvas.Viewport.Pan);
    Assert.True(canvas.Viewport.Zoom > 1);
    Assert.Single(((FakeOpenSystem)viewModel.Map.OpenSystem).Calls, call => call == nameof(IOpenSystem.AddBuildUnit));
  }

  [AvaloniaFact]
  public void DragABox_MovesItAndItStaysWhenAnotherComponentIsAdded()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    MapBoxViewModel box = Assert.Single(canvas.Level!.Boxes);
    Rect boundsBefore = canvas.LaidOutBoxes[box.Key];
    int pendingChangesBefore = ((FakeOpenSystem)viewModel.Map!.OpenSystem).Calls.Count;
    Vector drag = new Vector(80, 0);

    // When
    DragFrom(window, canvas, canvas.Viewport.ToScreenPoint(boundsBefore.Center), drag);
    Rect boundsAfterDrag = canvas.LaidOutBoxes[box.Key];
    int pendingChangesAfterDrag = ((FakeOpenSystem)viewModel.Map!.OpenSystem).Calls.Count;
    AddComponent(viewModel, dialogs, "billing");
    window.UpdateLayout();

    // Then
    Assert.Equal(box.Key, viewModel.Map.Level.Selection.SingleBox?.Key);
    Assert.Equal(boundsBefore.TopLeft + drag, boundsAfterDrag.TopLeft);
    Assert.Equal(pendingChangesBefore, pendingChangesAfterDrag);
    Assert.Equal(boundsAfterDrag, canvas.LaidOutBoxes[box.Key]);
  }

  [AvaloniaFact]
  public void BackButton_AfterDrillingIn_ShowsTheLevelBefore()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    OpenOrdersComponent(window, viewModel);

    // When
    BackButtonOf(window).Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.IsType<SystemLevelViewModel>(CanvasOf(window).Level);
  }

  [AvaloniaFact]
  public void ForwardButton_AfterBack_ShowsTheLevelAgain()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    OpenOrdersComponent(window, viewModel);
    BackButtonOf(window).Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // When
    ForwardButtonOf(window).Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(CanvasOf(window).Level);
    Assert.Equal(ItemId.Parse("orders"), level.ComponentId);
  }

  [AvaloniaFact]
  public void GoBack_RestoresTheZoomOfThatVisit()
  {
    // Given: the system level is zoomed on the first visit, then zoomed further on a later one.
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    WheelAt(window, canvas, new Point(100, 100), 2);
    double firstVisitZoom = canvas.Viewport.Zoom;
    OpenOrdersComponent(window, viewModel);
    BreadcrumbViewModel systemCrumb = viewModel.Map!.Breadcrumbs[^2];
    systemCrumb.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    WheelAt(window, canvas, new Point(100, 100), 2);
    double laterVisitZoom = canvas.Viewport.Zoom;

    // When
    BackButtonOf(window).Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    BackButtonOf(window).Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.IsType<SystemLevelViewModel>(canvas.Level);
    Assert.NotEqual(firstVisitZoom, laterVisitZoom);
    Assert.Equal(firstVisitZoom, canvas.Viewport.Zoom);
  }

  [AvaloniaFact]
  public void BackDropDown_PickAnEarlierPlace_ShowsIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders", "billing");
    string systemCrumb = viewModel.Map!.Breadcrumbs[^1].Text;
    OpenOrdersComponent(window, viewModel);
    viewModel.Map.OpenComponent(ItemId.Parse("billing"));
    Dispatcher.UIThread.RunJobs();
    SplitButton back = BackButtonOf(window);
    MenuFlyout list = Assert.IsType<MenuFlyout>(back.Flyout);
    list.ShowAt(back);
    Dispatcher.UIThread.RunJobs();
    List<MenuItem> items = window.GetVisualDescendants().OfType<MenuFlyoutPresenter>().SelectMany(presenter => presenter.GetRealizedContainers()).OfType<MenuItem>().ToList();

    // When
    MenuItem systemItem = items.Single(item => Equals(item.Header, systemCrumb));
    systemItem.Command!.Execute(systemItem.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(2, items.Count);
    Assert.IsType<SystemLevelViewModel>(CanvasOf(window).Level);
  }

  [AvaloniaFact]
  public void GoBack_ToATypeRemovedByARefresh_ComesBackAndSaysSo()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
    CodeScopeRef orderScope = CodeScopeRef.ForBox(CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Order")));
    bool isOrderGone = false;
    openSystem.AnswerCodeMap(request =>
    {
      if (isOrderGone && request.Scope == orderScope)
      {
        throw new DomainRuleException("There's no such type.");
      }

      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    });
    OpenOrdersComponent(window, viewModel);
    viewModel.Map.OpenCode(orderScope);
    Dispatcher.UIThread.RunJobs();
    viewModel.Map.OpenCode(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api)));
    Dispatcher.UIThread.RunJobs();
    MapLevelViewModel apiLevel = viewModel.Map.Level;
    isOrderGone = true;
    openSystem.RefreshAllCode(new RecordingProgress<GenerationProgressDto>());
    Dispatcher.UIThread.RunJobs();

    // When
    BackButtonOf(window).Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Same(apiLevel, CanvasOf(window).Level);
    Assert.Equal(new[] { MapText.PlaceGone }, dialogs.ErrorsShown);
  }

  [AvaloniaFact]
  public void MouseBackAndForwardButtons_MoveThroughTheHistory()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    OpenOrdersComponent(window, viewModel);
    MapCanvas canvas = CanvasOf(window);
    Point emptySpace = canvas.TranslatePoint(new Point(canvas.Bounds.Width - 20, canvas.Bounds.Height - 20), window)!.Value;

    // When
    window.MouseDown(emptySpace, MouseButton.XButton1);
    window.MouseUp(emptySpace, MouseButton.XButton1);
    Dispatcher.UIThread.RunJobs();
    MapLevelViewModel? afterBack = canvas.Level;
    window.MouseDown(emptySpace, MouseButton.XButton2);
    window.MouseUp(emptySpace, MouseButton.XButton2);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.IsType<SystemLevelViewModel>(afterBack);
    Assert.IsType<ComponentLevelViewModel>(canvas.Level);
  }

  [AvaloniaFact]
  public void BackList_ShowsOnlyActiveTabsPlaces()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    MapTabViewModel first = viewModel.Map!.Tabs.Active;
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.NewTabInFront);
    Dispatcher.UIThread.RunJobs();
    OpenOrdersComponent(window, viewModel);
    SplitButton back = BackButtonOf(window);
    int placesInSecondTab = ((MenuFlyout)back.Flyout!).Items.Count;

    // When
    viewModel.Map.ShowTab(first);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(2, placesInSecondTab);
    Assert.Empty(((MenuFlyout)back.Flyout!).Items);
    Assert.False(back.IsEffectivelyEnabled);
  }

  [AvaloniaFact]
  public void CtrlClickBack_OpensBackPlaceInNewTab()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    OpenOrdersComponent(window, viewModel);
    MapTabViewModel origin = viewModel.Map!.Tabs.Active;
    SplitButton back = BackButtonOf(window);
    Point leftPartOnButton = new Point(6, back.Bounds.Height / 2);
    Point leftPart = back.TranslatePoint(leftPartOnButton, window)!.Value;

    // When
    window.MouseDown(leftPart, MouseButton.Left, RawInputModifiers.Control);
    window.MouseUp(leftPart, MouseButton.Left, RawInputModifiers.Control);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(2, viewModel.Map.Tabs.Tabs.Count);
    Assert.NotSame(origin, viewModel.Map.Tabs.Active);
    Assert.IsType<SystemLevelViewModel>(CanvasOf(window).Level);
    Assert.IsType<ComponentLevelViewModel>(origin.Current?.Level);
  }

  private static void WheelAt(MainWindow window, MapCanvas canvas, Point canvasPoint, double steps)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseWheel(windowPoint, new Vector(0, steps));
    window.UpdateLayout();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static void ClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
  }

  private static void DragFrom(MainWindow window, MapCanvas canvas, Point canvasPoint, Vector distance)
  {
    Point start = canvas.TranslatePoint(canvasPoint, window)!.Value;
    Point end = start + distance;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + (distance / 2), RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    window.UpdateLayout();
  }

  private static SplitButton BackButtonOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<SplitButton>(SystemMapView.BackButtonName)!;
  }

  private static Button ForwardButtonOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<Button>(SystemMapView.ForwardButtonName)!;
  }

  private static void OpenOrdersComponent(MainWindow window, MainWindowViewModel viewModel)
  {
    ItemId ordersId = ItemId.Parse("orders");
    viewModel.Map!.OpenSystem.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null, null);
    viewModel.Map.OpenComponent(ordersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    return new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
  }

  private static void StartSystemWithComponents(
    MainWindow window,
    MainWindowViewModel viewModel,
    ScriptedDialogService dialogs,
    params string[] componentIds)
  {
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    foreach (string componentId in componentIds)
    {
      AddComponent(viewModel, dialogs, componentId);
    }

    window.UpdateLayout();
  }

  private static void AddComponent(MainWindowViewModel viewModel, ScriptedDialogService dialogs, string componentId)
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
}
