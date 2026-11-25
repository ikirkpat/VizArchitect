using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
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

  [Fact]
  public async Task Save_FirstTime_AsksForAFolderChecksItThenSaves_AndTheStarGoes()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    MainWindowViewModel viewModel = NewViewModel(dialogs, store);
    await CreateSystem(viewModel, dialogs);
    string folderPath = "/systems/shop";
    dialogs.AnswerFolderToSave(folderPath);

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    FakeSystemFolderStore.SaveCall call = Assert.Single(store.SaveCalls);
    Assert.Equal(folderPath, call.FolderPath);
    Assert.Equal("Shop" + WindowText.TitleSeparator + WindowText.AppName, viewModel.Title);
  }

  [Fact]
  public async Task Save_WhenTheFolderIsNotUsable_ShowsWhyAndAsksAgain()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    MainWindowViewModel viewModel = NewViewModel(dialogs, store);
    await CreateSystem(viewModel, dialogs);
    string reason = "This folder isn't empty.";
    string usableFolder = "/systems/empty";
    store.AnswerFolderCheck(FolderCheck.NotUsable(reason));
    dialogs.AnswerFolderToSave("/systems/full");
    dialogs.AnswerFolderToSave(usableFolder);

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { reason }, dialogs.ErrorsShown);
    Assert.Equal(usableFolder, Assert.Single(store.SaveCalls).FolderPath);
  }

  [Fact]
  public async Task Save_WhenFolderPickingIsCancelled_KeepsTheUnsavedWork()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    MainWindowViewModel viewModel = NewViewModel(dialogs, store);
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerFolderToSave(null);

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(store.SaveCalls);
    Assert.True(viewModel.Map!.OpenSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task Save_WhenTheStoreFails_ShowsTheErrorAndKeepsTheStar()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    MainWindowViewModel viewModel = NewViewModel(dialogs, store);
    await CreateSystem(viewModel, dialogs);
    string failure = "Disk full";
    store.SaveFailure = new IOException(failure);
    dialogs.AnswerFolderToSave("/systems/shop");

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.Contains(failure, Assert.Single(dialogs.ErrorsShown));
    Assert.StartsWith(WindowText.UnsavedMark, viewModel.Title);
  }

  [Fact]
  public async Task Save_SecondTime_DoesNotAskForAFolder()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    MainWindowViewModel viewModel = NewViewModel(dialogs, store);
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerFolderToSave("/systems/shop");
    await viewModel.SaveCommand.ExecuteAsync(null);
    viewModel.Map!.OpenSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(2, store.SaveCalls.Count);
  }

  [Fact]
  public async Task SaveCommand_CanExecuteOnlyWithUnsavedChanges()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs, new FakeSystemFolderStore());
    await CreateSystem(viewModel, dialogs);
    bool couldSaveBefore = viewModel.SaveCommand.CanExecute(null);
    dialogs.AnswerFolderToSave("/systems/shop");

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.True(couldSaveBefore);
    Assert.False(viewModel.SaveCommand.CanExecute(null));
  }

  [Fact]
  public async Task OpenSystem_ShowsTheLoadedSystemWithoutAStar()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = "/systems/shop";
    string name = "Shop";
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), name, null));
    MainWindowViewModel viewModel = NewViewModel(dialogs, store);
    dialogs.AnswerFolderToOpen(folderPath);

    // When
    await viewModel.OpenSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(folderPath, viewModel.Map!.OpenSystem.FolderPath);
    Assert.Equal(name + WindowText.TitleSeparator + WindowText.AppName, viewModel.Title);
  }

  [Fact]
  public async Task OpenSystem_WhenTheFolderIsNotASystem_ShowsTheErrorAndKeepsWhatWasOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string problem = "This folder isn't a system folder.";
    store.LoadFailure = new SystemFolderException(problem);
    MainWindowViewModel viewModel = NewViewModel(dialogs, store);
    dialogs.AnswerFolderToOpen("/somewhere/else");

    // When
    await viewModel.OpenSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { problem }, dialogs.ErrorsShown);
    Assert.Null(viewModel.Map);
  }

  [Fact]
  public async Task OpenSystem_WhenTheFolderCannotBeRead_ShowsTheErrorAndKeepsWhatWasOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string problem = "Access to the path is denied.";
    store.LoadFailure = new IOException(problem);
    MainWindowViewModel viewModel = NewViewModel(dialogs, store);
    dialogs.AnswerFolderToOpen("/locked/shop");

    // When
    await viewModel.OpenSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Contains(problem, Assert.Single(dialogs.ErrorsShown));
    Assert.Null(viewModel.Map);
  }

  [Fact]
  public async Task OpenSystem_WhenPickingIsCancelled_ChangesNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    dialogs.AnswerFolderToOpen(null);

    // When
    await viewModel.OpenSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Null(viewModel.Map);
    Assert.Empty(dialogs.ErrorsShown);
  }

  [Fact]
  public async Task NewSystem_WithUnsavedWork_Cancel_KeepsTheCurrentSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    SystemMapViewModel currentMap = viewModel.Map!;
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);

    // When
    await viewModel.NewSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Same(currentMap, viewModel.Map);
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
  }

  [Fact]
  public async Task OpenSystem_WithUnsavedWork_Cancel_KeepsTheCurrentSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    SystemMapViewModel currentMap = viewModel.Map!;
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);

    // When
    await viewModel.OpenSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Same(currentMap, viewModel.Map);
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
  }

  [Fact]
  public async Task ConfirmClose_WithUnsavedWork_Cancel_ReturnsFalse()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);

    // When
    bool canClose = await viewModel.ConfirmClose();

    // Then
    Assert.False(canClose);
  }

  [Fact]
  public async Task Exit_WithUnsavedWork_AsksBeforeClosing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);
    int closeRequests = 0;
    viewModel.CloseRequested += (sender, args) => closeRequests++;

    // When
    await viewModel.ExitCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.Equal(0, closeRequests);
  }

  [Fact]
  public async Task EditSystemCodeLocation_CanRunOnlyWithASystemOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    bool couldRunWithNoSystem = viewModel.EditSystemCodeLocationCommand.CanExecute(null);

    // When
    await CreateSystem(viewModel, dialogs);

    // Then
    Assert.False(couldRunWithNoSystem);
    Assert.True(viewModel.EditSystemCodeLocationCommand.CanExecute(null));
  }

  [Fact]
  public async Task EditSystemCodeLocation_SetsTheCodeLocationThroughItsDialog()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    string codePath = Path.GetFullPath("/code/shop");
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeLocationDialogViewModel dialog = (CodeLocationDialogViewModel)dialogViewModel;
      dialog.CodePath = codePath;
      return dialog.Confirm();
    });

    // When
    await viewModel.EditSystemCodeLocationCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(codePath, viewModel.Map!.OpenSystem.CodeLocation);
  }

  private static async Task CreateSystem(MainWindowViewModel viewModel, ScriptedDialogService dialogs)
  {
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });

    await viewModel.NewSystemCommand.ExecuteAsync(null);
  }

  private static MainWindowViewModel NewViewModel(ScriptedDialogService dialogs)
  {
    return NewViewModel(dialogs, new FakeSystemFolderStore());
  }

  private static MainWindowViewModel NewViewModel(ScriptedDialogService dialogs, FakeSystemFolderStore store)
  {
    SystemSessions sessions = new SystemSessions(store, new FakeCodeLocationSettings());
    return new MainWindowViewModel(sessions, dialogs);
  }
}
