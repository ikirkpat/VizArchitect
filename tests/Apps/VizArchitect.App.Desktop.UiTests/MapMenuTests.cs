using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;

namespace VizArchitect.App.Desktop.UiTests;

public class MapMenuTests
{
  [AvaloniaFact]
  public void RightClickEmptySpace_AddComponent_PutsTheBoxWhereYouClicked()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher());
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystem(window, dialogs);
    MapCanvas canvas = CanvasOf(window);
    string newComponentId = "billing";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      dialog.IdText = newComponentId;
      dialog.Name = "Billing";
      return dialog.Confirm();
    });
    Point rightClickSpot = new Point(300, 200);

    // When
    RightClickAt(window, canvas, rightClickSpot);
    ContextMenu menu = canvas.MapMenu!;
    bool isMenuOpen = menu.IsOpen;
    List<MenuItem> menuItems = menu.GetRealizedContainers().OfType<MenuItem>().ToList();
    MenuItem addComponent = Assert.Single(menuItems);
    addComponent.Command!.Execute(addComponent.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(isMenuOpen);
    Assert.Equal(MapText.AddComponent, addComponent.Header);
    Assert.Null(viewModel.Map!.Level.SelectedBox);
    Point expectedTopLeft = canvas.Viewport.ToMapPoint(rightClickSpot);
    Assert.Equal(expectedTopLeft, canvas.LaidOutBoxes[newComponentId].TopLeft);
  }

  [AvaloniaFact]
  public void ButtonRow_HasEditSystemAndRefreshAllCode()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher());
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    // When
    StartSystem(window, dialogs);

    // Then
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    ItemsControl breadcrumbs = mapView.FindControl<ItemsControl>(SystemMapView.BreadcrumbsName)!;

    List<string?> buttonNames = mapView
      .GetVisualDescendants()
      .OfType<Button>()
      .Where(button => !button.GetVisualAncestors().Contains(breadcrumbs))
      .Where(button => button.IsEffectivelyVisible)
      .Select(button => button.Name)
      .ToList();

    Assert.Equal(new[] { SystemMapView.EditSystemDetailsButtonName, SystemMapView.RefreshAllCodeButtonName }, buttonNames);
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static void StartSystem(MainWindow window, ScriptedDialogService dialogs)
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
    window.UpdateLayout();
  }
}
