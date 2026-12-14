using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;

namespace VizArchitect.App.Desktop.UiTests;

public class LeaveTests
{
  [AvaloniaFact]
  public void ClosingWithUnsavedWork_AsksAndCancelKeepsTheWindowOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);
    window.Show();
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // When
    window.Close();
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.True(window.IsVisible);
  }
}
