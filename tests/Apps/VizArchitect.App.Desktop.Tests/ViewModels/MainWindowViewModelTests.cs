using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MainWindowViewModelTests
{
  [Fact]
  public void WithNoSystemOpen_TitleIsAppNameAndSaveCannotExecute()
  {
    // When
    MainWindowViewModel viewModel = NewViewModel(new ScriptedDialogService());

    // Then
    Assert.Equal(WindowText.AppName, viewModel.Title);
    Assert.Null(viewModel.Map);
    Assert.False(viewModel.SaveCommand.CanExecute(null));
  }

  [Fact]
  public async Task NewSystem_WhenConfirmed_OpensTheSystemWithAStarredTitle()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    string name = "Shop";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = name;
      return dialog.Confirm();
    });

    // When
    await viewModel.NewSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(WindowText.UnsavedMark + name + WindowText.TitleSeparator + WindowText.AppName, viewModel.Title);
    Assert.NotNull(viewModel.Map);
    Assert.True(viewModel.SaveCommand.CanExecute(null));
  }

  [Fact]
  public async Task NewSystem_WhenCancelled_KeepsNoSystemOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    dialogs.AnswerDialog(dialogViewModel => false);

    // When
    await viewModel.NewSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Null(viewModel.Map);
    Assert.Equal(WindowText.AppName, viewModel.Title);
  }

  private static MainWindowViewModel NewViewModel(ScriptedDialogService dialogs)
  {
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    return new MainWindowViewModel(sessions, dialogs);
  }
}
