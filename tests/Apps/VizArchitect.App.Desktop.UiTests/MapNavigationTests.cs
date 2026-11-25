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
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Tests.Fakes;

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
    ComponentBoxViewModel box = Assert.Single(canvas.Boxes!);
    Point boxTopLeft = canvas.LaidOutBoxes[box.Key].TopLeft;
    Point boxOnScreenBefore = canvas.Viewport.ToScreenPoint(boxTopLeft);
    ClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[box.Key].Center));
    int pendingChangesBefore = viewModel.Map!.OpenSystem.PendingChanges.Count;
    Vector drag = new Vector(50, 0);
    Point emptySpace = new Point(canvas.Bounds.Width - 20, canvas.Bounds.Height - 20);

    // When
    DragFrom(window, canvas, emptySpace, drag);

    // Then
    Point boxOnScreenAfter = canvas.Viewport.ToScreenPoint(boxTopLeft);
    Assert.Equal(boxOnScreenBefore + drag, boxOnScreenAfter);
    Assert.Null(viewModel.Map.SelectedBox);
    Assert.Equal(pendingChangesBefore, viewModel.Map.OpenSystem.PendingChanges.Count);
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
    ComponentBoxViewModel box = Assert.Single(canvas.Boxes!);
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
  public void DragABox_MovesItAndItStaysWhenAnotherComponentIsAdded()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponents(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    ComponentBoxViewModel box = Assert.Single(canvas.Boxes!);
    Rect boundsBefore = canvas.LaidOutBoxes[box.Key];
    int pendingChangesBefore = viewModel.Map!.OpenSystem.PendingChanges.Count;
    Vector drag = new Vector(80, 0);

    // When
    DragFrom(window, canvas, canvas.Viewport.ToScreenPoint(boundsBefore.Center), drag);
    Rect boundsAfterDrag = canvas.LaidOutBoxes[box.Key];
    int pendingChangesAfterDrag = viewModel.Map.OpenSystem.PendingChanges.Count;
    AddComponent(viewModel, dialogs, "billing");
    window.UpdateLayout();

    // Then
    Assert.Equal(box.Key, viewModel.Map.SelectedBox?.Key);
    Assert.Equal(boundsBefore.TopLeft + drag, boundsAfterDrag.TopLeft);
    Assert.Equal(pendingChangesBefore, pendingChangesAfterDrag);
    Assert.Equal(boundsAfterDrag, canvas.LaidOutBoxes[box.Key]);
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

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs)
  {
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    return new MainWindowViewModel(sessions, dialogs);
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
    viewModel.Map!.AddComponentCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
  }
}
