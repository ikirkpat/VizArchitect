using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.UiTests;

public class ComponentTests
{
  [AvaloniaFact]
  public void AddComponent_ShowsItsBoxOnTheMap()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs);
    MainWindow window = new MainWindow(viewModel);
    string name = "Orders";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      dialog.IdText = "orders";
      dialog.Name = name;
      return dialog.Confirm();
    });
    window.Show();
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;

    // When
    mapView.FindControl<Button>(SystemMapView.AddComponentButtonName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    ComponentBoxViewModel box = Assert.Single(canvas.Boxes!);
    Assert.Equal(name, box.Name);
    Rect boxBounds = canvas.LaidOutBoxes[box.Key];
    Point clickPoint = canvas.TranslatePoint(boxBounds.Center, window)!.Value;
    window.MouseDown(clickPoint, MouseButton.Left);
    window.MouseUp(clickPoint, MouseButton.Left);
    Assert.Same(box, viewModel.Map!.SelectedBox);
  }

  [AvaloniaFact]
  public void RemoveComponent_AsksThenRemovesTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs);
    MainWindow window = new MainWindow(viewModel);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      dialog.IdText = "orders";
      dialog.Name = "Orders";
      return dialog.Confirm();
    });
    dialogs.AnswerConfirm(true);
    window.Show();
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    mapView.FindControl<Button>(SystemMapView.AddComponentButtonName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    viewModel.Map!.SelectedBox = viewModel.Map.Boxes[0];
    Dispatcher.UIThread.RunJobs();

    // When
    mapView.FindControl<Button>(SystemMapView.RemoveComponentButtonName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(canvas.Boxes!);
  }
}

