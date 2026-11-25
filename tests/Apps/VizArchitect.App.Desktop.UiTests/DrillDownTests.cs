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
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.UiTests;

public class DrillDownTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [AvaloniaFact]
  public void DoubleClickAComponent_ShowsItsBuildUnits()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    Point ordersCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[OrdersId.Value].Center);
    int pendingChangesBefore = viewModel.Map!.OpenSystem.PendingChanges.Count;

    // When
    DoubleClickAt(window, canvas, ordersCenter);

    // Then
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(canvas.Level);
    Assert.Equal(OrdersId, level.ComponentId);
    Assert.Equal(new[] { "api" }, canvas.LaidOutBoxes.Keys);
    Assert.Equal(pendingChangesBefore, viewModel.Map.OpenSystem.PendingChanges.Count);
  }

  [AvaloniaFact]
  public void RightClickAComponent_Open_ShowsItsLevel()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrdersAndItsApi(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    Point ordersCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[OrdersId.Value].Center);

    // When
    RightClickAt(window, canvas, ordersCenter);
    List<MenuItem> menuItems = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().ToList();
    List<object?> headers = menuItems.Select(item => item.Header).ToList();
    MenuItem open = menuItems.Single(item => Equals(item.Header, MapText.Open));
    open.Command!.Execute(open.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(new object?[] { MapText.Open, MapText.EditComponent, MapText.RenameComponent, MapText.RemoveComponent }, headers);
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(canvas.Level);
    Assert.Equal(OrdersId, level.ComponentId);
  }

  private static void DoubleClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs)
  {
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    return new MainWindowViewModel(sessions, dialogs);
  }

  private static void StartSystemWithOrdersAndItsApi(
    MainWindow window,
    MainWindowViewModel viewModel,
    ScriptedDialogService dialogs)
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

    OpenSystem openSystem = viewModel.Map!.OpenSystem;
    openSystem.Apply(new AddComponentChange(OrdersId, "Orders", null));
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "Orders API", null, null));
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }
}
