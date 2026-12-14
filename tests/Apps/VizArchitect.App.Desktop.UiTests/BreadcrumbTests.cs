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
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class BreadcrumbTests
{
  [AvaloniaFact]
  public void BreadcrumbMenu_OpenInNewTab()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    viewModel.Map!.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    Button systemCrumb = BreadcrumbButtons(window)[1];
    systemCrumb.ContextMenu!.Open(systemCrumb);
    Dispatcher.UIThread.RunJobs();
    MenuItem openInNewTab = systemCrumb.ContextMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, MapText.OpenInNewTab));

    // When
    openInNewTab.Command!.Execute(openInNewTab.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(2, viewModel.Map.Tabs.Tabs.Count);
    Assert.IsType<SystemLevelViewModel>(CanvasOf(window).Level);
  }

  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [AvaloniaFact]
  public void ClickTheSystemBreadcrumb_GoesBackWithTheViewAsItWas()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    MapLevelViewModel systemLevel = canvas.Level!;
    WheelAt(window, canvas, new Point(100, 100), 2);
    double systemZoom = canvas.Viewport.Zoom;
    Vector systemPan = canvas.Viewport.Pan;
    viewModel.Map!.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    double zoomInComponent = canvas.Viewport.Zoom;

    // When
    Button systemCrumb = BreadcrumbButtons(window)[1];
    systemCrumb.Command!.Execute(systemCrumb.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(1, zoomInComponent);
    Assert.Same(systemLevel, canvas.Level);
    Assert.Equal(systemZoom, canvas.Viewport.Zoom);
    Assert.Equal(systemPan, canvas.Viewport.Pan);
  }

  [AvaloniaFact]
  public void OpenTheSameComponentAgain_StartsAtTheStartingViewAndKeepsItsBoxes()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    viewModel.Map!.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    Point apiCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["api"].Center);
    DragFrom(window, canvas, apiCenter, new Vector(80, 40));
    Rect droppedAt = canvas.LaidOutBoxes["api"];
    WheelAt(window, canvas, new Point(100, 100), 2);
    viewModel.Map.GoToSystemLevelCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // When
    viewModel.Map.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(1, canvas.Viewport.Zoom);
    Assert.Equal(droppedAt, canvas.LaidOutBoxes["api"]);
  }

  [AvaloniaFact]
  public void NewSystemWhileInAComponent_ShowsTheNewSystemsLevel()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    viewModel.Map!.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    WheelAt(window, canvas, new Point(100, 100), 2);
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);

    // When
    StartSystem(window, dialogs, "store");

    // Then
    Assert.IsType<SystemLevelViewModel>(canvas.Level);
    Assert.Equal(1, canvas.Viewport.Zoom);
    Assert.Equal(new object?[] { MapText.World, "Store" }, BreadcrumbButtons(window).Select(button => button.Content));
  }

  private static List<Button> BreadcrumbButtons(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    ItemsControl breadcrumbs = mapView.FindControl<ItemsControl>(SystemMapView.BreadcrumbsName)!;
    return breadcrumbs.GetVisualDescendants().OfType<Button>().ToList();
  }

  private static void WheelAt(MainWindow window, MapCanvas canvas, Point canvasPoint, double steps)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseWheel(windowPoint, new Vector(0, steps));
    window.UpdateLayout();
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

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    return new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
  }

  private static void StartSystem(MainWindow window, ScriptedDialogService dialogs, string systemId)
  {
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = systemId;
      dialog.Name = char.ToUpperInvariant(systemId[0]) + systemId.Substring(1);
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static void StartSystemWithOrdersAndItsApi(
    MainWindow window,
    MainWindowViewModel viewModel,
    ScriptedDialogService dialogs)
  {
    StartSystem(window, dialogs, "shop");

    IOpenSystem openSystem = viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }
}
