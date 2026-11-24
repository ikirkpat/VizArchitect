using VizArchitect.App.Desktop.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.IntegrationTests;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.UiTests;

public class SaveTests
{
  [AvaloniaFact]
  public async Task FileSave_AfterNewSystem_WritesTheFolderClearsTheStarAndGreysOutSave()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFolder = temp.PathOf("shop");
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemSessions sessions = new SystemSessions(new JsonSystemFolderStore(), new FakeCodeLocationSettings());
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs);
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
    Assert.True(File.Exists(Path.Combine(systemFolder, "system.json")));
    Assert.Equal(name + WindowText.TitleSeparator + WindowText.AppName, window.Title);
    Assert.False(save.IsEffectivelyEnabled);
  }
}
