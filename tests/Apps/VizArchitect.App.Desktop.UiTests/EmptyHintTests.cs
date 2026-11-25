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

public class EmptyHintTests
{
  [AvaloniaFact]
  public void EmptySystemLevel_ShowsTheHint()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    // When
    StartSystem(window, dialogs);

    // Then
    TextBlock hint = HintOf(window);
    Assert.True(hint.IsEffectivelyVisible);
    Assert.Equal(MapText.EmptySystemHint, hint.Text);
  }

  [AvaloniaFact]
  public void EmptyComponentLevel_ShowsTheHintAndRightClickStillOpensTheMenu()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystem(window, dialogs);
    ItemId ordersId = ItemId.Parse("orders");
    viewModel.Map!.OpenSystem.Apply(new AddComponentChange(ordersId, "Orders", null));

    // When
    viewModel.Map.OpenComponent(ordersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    TextBlock hint = HintOf(window);
    MapCanvas canvas = CanvasOf(window);
    Point hintCenter = hint.TranslatePoint(new Point(hint.Bounds.Width / 2, hint.Bounds.Height / 2), window)!.Value;
    window.MouseDown(hintCenter, MouseButton.Right);
    window.MouseUp(hintCenter, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(hint.IsEffectivelyVisible);
    Assert.Equal(MapText.EmptyComponentHint, hint.Text);
    Assert.True(canvas.MapMenu!.IsOpen);
  }

  private static TextBlock HintOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<TextBlock>(SystemMapView.EmptyHintName)!;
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
