using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.UiTests;

public class LeaveTests
{
  [AvaloniaFact]
  public void ClosingWithUnsavedWork_AsksAndCancelKeepsTheWindowOpen()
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
