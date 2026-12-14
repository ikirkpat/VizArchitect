using VizArchitect.App.Desktop.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;

namespace VizArchitect.App.Desktop.UiTests;

public class SystemDetailsTests
{
  [AvaloniaFact]
  public void EditSystemDetails_UpdatesTheWindowTitle()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    string newName = "Web shop";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    dialogs.AnswerDialog(dialogViewModel =>
    {
      SystemDetailsDialogViewModel dialog = (SystemDetailsDialogViewModel)dialogViewModel;
      dialog.Name = newName;
      return dialog.Confirm();
    });
    window.Show();
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // When
    window.FindControl<MenuItem>(MainWindow.EditSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.UnsavedMark + newName + WindowText.TitleSeparator + WindowText.AppName, window.Title);
  }

  [AvaloniaFact]
  public void MapView_HasNoEditSystemOrRefreshButtons()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.Show();

    // When
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    Assert.Null(mapView.FindControl<Button>("EditSystemDetailsButton"));
    Assert.Null(mapView.FindControl<Button>("RefreshAllCodeButton"));
  }
}
