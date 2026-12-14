using VizArchitect.App.Desktop.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;

namespace VizArchitect.App.Desktop.UiTests;

public class ComponentTests
{
  [AvaloniaFact]
  public void AddComponent_ShowsItsBoxOnTheMap()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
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
    AddComponentFromTheMapMenu(window, mapView);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    MapBoxViewModel box = Assert.Single(canvas.Level!.Boxes);
    Assert.Equal(name, box.Name);
    Rect boxBounds = canvas.LaidOutBoxes[box.Key];
    Point clickPoint = canvas.TranslatePoint(boxBounds.Center, window)!.Value;
    window.MouseDown(clickPoint, MouseButton.Left);
    window.MouseUp(clickPoint, MouseButton.Left);
    Assert.Same(box, viewModel.Map!.Level.Selection.SingleBox);
  }

  private static void AddComponentFromTheMapMenu(MainWindow window, SystemMapView mapView)
  {
    window.UpdateLayout();
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    Point emptySpace = new Point(canvas.Bounds.Width - 200, canvas.Bounds.Height - 100);
    Point windowPoint = canvas.TranslatePoint(emptySpace, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();

    MenuItem addComponent = canvas.MapMenu!
      .GetRealizedContainers()
      .OfType<MenuItem>()
      .Single(item => Equals(item.Header, MapText.AddComponent));

    addComponent.Command!.Execute(null);
  }
}
