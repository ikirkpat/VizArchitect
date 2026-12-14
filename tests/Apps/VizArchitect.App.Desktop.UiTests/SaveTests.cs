using VizArchitect.App.Desktop.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;

namespace VizArchitect.App.Desktop.UiTests;

public class SaveTests
{
  [AvaloniaFact]
  public async Task FileSave_AfterNewSystem_SavesToTheFolderClearsTheStarAndGreysOutSave()
  {
    // Given
    string systemFolder = Path.GetFullPath("/systems/shop");
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    string name = "Shop";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = name;
      return dialog.Confirm();
    });
    dialogs.AnswerFolderToSave(systemFolder);
    window.Show();
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    MenuItem save = window.FindControl<MenuItem>(MainWindow.SaveMenuItemName)!;

    // When
    IAsyncRelayCommand saveCommand = (IAsyncRelayCommand)save.Command!;
    await saveCommand.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(systemFolder, sessions.Created[0].SavedTo);
    Assert.Equal(name + WindowText.TitleSeparator + WindowText.AppName, window.Title);
    Assert.False(save.IsEffectivelyEnabled);
  }
}
