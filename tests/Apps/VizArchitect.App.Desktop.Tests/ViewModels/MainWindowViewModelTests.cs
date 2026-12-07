using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MainWindowViewModelTests
{
  private static readonly DateTimeOffset TwentyToEleven = new DateTime(2026, 11, 30, 10, 42, 0, DateTimeKind.Local);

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
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    string folderPath = "/systems/shop";
    dialogs.AnswerFolderToSave(folderPath);

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(folderPath, sessions.Created[0].SavedTo);
    Assert.Equal("Shop" + WindowText.TitleSeparator + WindowText.AppName, viewModel.Title);
  }

  [Fact]
  public async Task Save_WhenTheFolderIsNotUsable_ShowsWhyAndAsksAgain()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    string reason = "This folder isn't empty.";
    string usableFolder = "/systems/empty";
    sessions.AnswerFolderCheck(new FolderCheckDto(false, reason));
    dialogs.AnswerFolderToSave("/systems/full");
    dialogs.AnswerFolderToSave(usableFolder);

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { reason }, dialogs.ErrorsShown);
    Assert.Equal(usableFolder, sessions.Created[0].SavedTo);
  }

  [Fact]
  public async Task Save_WhenFolderPickingIsCancelled_KeepsTheUnsavedWork()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerFolderToSave(null);

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.DoesNotContain(nameof(IOpenSystem.Save), sessions.Created[0].Calls);
    Assert.True(viewModel.Map!.OpenSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task Save_WhenTheStoreFails_ShowsTheErrorAndKeepsTheStar()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    string failure = "Disk full";
    sessions.Created[0].FailSaveWith(new IOException(failure));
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
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerFolderToSave("/systems/shop");
    await viewModel.SaveCommand.ExecuteAsync(null);
    viewModel.Map!.OpenSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(2, sessions.Created[0].Calls.Count(call => call == nameof(IOpenSystem.Save)));
  }

  [Fact]
  public async Task SaveCommand_CanExecuteOnlyWithUnsavedChanges()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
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
    FakeSystemSessions sessions = new FakeSystemSessions();
    string folderPath = "/systems/shop";
    string name = "Shop";
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), name, null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), CodeGrouping.Namespace);
    sessions.PutSystem(folderPath, new FakeOpenSystem(saved, folderPath, false));
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemFileToOpen(folderPath);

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
    FakeSystemSessions sessions = new FakeSystemSessions();
    string problem = "This folder isn't a system folder.";
    sessions.FailOpenWith(new SystemFolderException(problem));
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemFileToOpen("/somewhere/else");

    // When
    await viewModel.OpenSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { problem }, dialogs.ErrorsShown);
    Assert.Null(viewModel.Map);
  }

  [Fact]
  public async Task OpenSystem_PickedSystemFile_OpensThatFile()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), CodeGrouping.Namespace);
    sessions.PutSystem("/s/shop.vas", new FakeOpenSystem(saved, "/s", false));
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemFileToOpen("/s/shop.vas");

    // When
    await viewModel.OpenSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("/s", viewModel.Map!.OpenSystem.FolderPath);
  }

  [Fact]
  public async Task OpenSystem_WhenTheFileIsntASystemFile_ShowsCoresMessage()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    string problem = "notes.txt isn't a system file: system files end in .vas.";
    sessions.FailOpenWith(new SystemFolderException(problem));
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemFileToOpen("/s/notes.txt");

    // When
    await viewModel.OpenSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { problem }, dialogs.ErrorsShown);
    Assert.Null(viewModel.Map);
  }

  [Fact]
  public async Task OpenSystem_WhileItOpens_ShowsOpeningWithTheSystemsName()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Online Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), CodeGrouping.Namespace);
    sessions.PutSystem("/s/shop.vas", new FakeOpenSystem(saved, "/s", false));
    sessions.HoldOpens();
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemFileToOpen("/s/shop.vas");

    // When
    Task opening = viewModel.OpenSystemCommand.ExecuteAsync(null);
    bool wasOpening = viewModel.IsOpening;
    string openingText = viewModel.OpeningText;
    sessions.ReleaseOpens();
    await opening;

    // Then
    Assert.True(wasOpening);
    Assert.Equal("Opening Online Shop…", openingText);
    Assert.False(viewModel.IsOpening);
    Assert.NotNull(viewModel.Map);
  }

  [Fact]
  public async Task OpenSystem_WhenItFails_EndsTheOpeningState()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.FailOpenWith(new SystemFolderException("This folder isn't a system folder: it has no .vas system file."));
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemFileToOpen("/s/shop.vas");

    // When
    await viewModel.OpenSystemCommand.ExecuteAsync(null);

    // Then
    Assert.False(viewModel.IsOpening);
    Assert.Single(dialogs.ErrorsShown);
  }

  [Fact]
  public async Task OpenStartupFile_WithASystemFile_ShowsThatSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), CodeGrouping.Namespace);
    sessions.PutSystem("/s/shop.vas", new FakeOpenSystem(saved, "/s", false));
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "/s/shop.vas");

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Equal("/s", viewModel.Map!.OpenSystem.FolderPath);
    Assert.Equal("Shop" + WindowText.TitleSeparator + WindowText.AppName, viewModel.Title);
  }

  [Fact]
  public async Task OpenStartupFile_WhenCoreRefuses_ShowsTheErrorAndStaysEmpty()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    string problem = "notes.txt isn't a system file: system files end in .vas.";
    sessions.FailOpenWith(new SystemFolderException(problem));
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "notes.txt");

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Equal(new[] { problem }, dialogs.ErrorsShown);
    Assert.Null(viewModel.Map);
  }

  [Fact]
  public async Task OpenStartupFile_APlanFile_AsksWhichSystemThenOpensThePlanFile()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    ItemId planId = ItemId.Parse("add-payments");
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), CodeGrouping.Namespace);
    FakeOpenSystem openSystem = new FakeOpenSystem(saved, "/s", false);
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), "/s/plans/add-payments.vap"));
    sessions.PutSystem("/s/shop.vas", openSystem);
    sessions.PutPlanFile("/s/plans/add-payments.vap", new PlanFileDto("/s/shop.vas", planId, "Add payments", true));
    PlanSystemDialogViewModel? asked = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      asked = (PlanSystemDialogViewModel)dialogViewModel;
      asked.UsePlansSystemCommand.Execute(null);
      return true;
    });
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "/s/plans/add-payments.vap");

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Equal(("Add payments", "/s/shop.vas"), (asked?.PlanTitle, asked?.SystemFilePath));
    Assert.Equal("/s", viewModel.Map!.OpenSystem.FolderPath);
    Assert.Equal(planId, viewModel.Map.OpenSystem.OpenPlanId);
    Assert.Empty(dialogs.ErrorsShown);
  }

  [Fact]
  public async Task OpenStartupFile_APlanFile_Cancelled_OpensNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    ItemId planId = ItemId.Parse("add-payments");
    sessions.PutPlanFile("/s/plans/add-payments.vap", new PlanFileDto("/s/shop.vas", planId, "Add payments", true));
    dialogs.AnswerDialog(dialogViewModel => false);
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "/s/plans/add-payments.vap");

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Null(viewModel.Map);
    Assert.Empty(dialogs.ErrorsShown);
  }

  [Fact]
  public async Task OpenStartupFile_WithAPlanFileThatCannotBeRead_ShowsTheErrorAndStaysEmpty()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "/s/plans/gone.vap");

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Equal(new[] { "There's no plan file /s/plans/gone.vap." }, dialogs.ErrorsShown);
    Assert.Null(viewModel.Map);
  }

  [Fact]
  public async Task OpenStartupFile_WithoutOne_OpensNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Null(viewModel.Map);
    Assert.Empty(sessions.OpenedEditorIds);
  }

  [Fact]
  public async Task OpenSystem_WhenTheFolderCannotBeRead_ShowsTheErrorAndKeepsWhatWasOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    string problem = "Access to the path is denied.";
    sessions.FailOpenWith(new IOException(problem));
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemFileToOpen("/locked/shop");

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
    dialogs.AnswerSystemFileToOpen(null);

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

  [Fact]
  public async Task WhenAnotherAppHoldsTheLock_IsReadOnlyAndTheBannerNamesItAndSince()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);
    MainWindowViewModel viewModel = opened.ViewModel;
    FakeOpenSystem openSystem = opened.OpenSystem;
    bool wasReadOnly = viewModel.IsReadOnly;

    // When
    openSystem.LockBy(EditLockHolder.CliSession, TwentyToEleven);

    // Then
    Assert.False(wasReadOnly);
    Assert.True(viewModel.IsReadOnly);
    Assert.Equal("Read only: the command-line app is editing this system (since 10:42).", viewModel.LockBannerText);
    Assert.True(viewModel.IsTakeOverShown);
  }

  [Fact]
  public async Task WhileReadOnly_EditingCommandsAreDisabled_ReadingCommandsAreNot()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);
    MainWindowViewModel viewModel = opened.ViewModel;
    FakeOpenSystem openSystem = opened.OpenSystem;

    // When
    openSystem.LockBy(EditLockHolder.Desktop, TwentyToEleven);

    // Then
    Assert.False(viewModel.EditSystemCodeLocationCommand.CanExecute(null));
    Assert.False(viewModel.RefreshAllCodeCommand.CanExecute(null));
    Assert.False(viewModel.GroupByFolderCommand.CanExecute(null));
    Assert.False(viewModel.Map!.EditSystemDetailsCommand.CanExecute(null));
    Assert.False(viewModel.IsTakeOverShown);
    Assert.True(viewModel.FindCommand.CanExecute(null));
    Assert.True(viewModel.FitToViewCommand.CanExecute(null));
    Assert.True(viewModel.ShowExternalPackagesCommand.CanExecute(null));
    Assert.True(viewModel.OpenSystemCommand.CanExecute(null));
  }

  [Fact]
  public async Task TakeOver_AsksFirst_ThenTakesOverTheSession()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);
    MainWindowViewModel viewModel = opened.ViewModel;
    FakeOpenSystem openSystem = opened.OpenSystem;
    openSystem.LockBy(EditLockHolder.CliSession, TwentyToEleven);
    dialogs.AnswerConfirm(true);

    // When
    await viewModel.TakeOverCommand.ExecuteAsync(null);

    // Then
    Assert.Contains(nameof(IOpenSystem.TakeOverEditLock), openSystem.Calls);
    Assert.False(viewModel.IsReadOnly);
    Assert.Null(viewModel.LockBannerText);
  }

  [Fact]
  public async Task TakeOver_Cancelled_DoesNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);
    MainWindowViewModel viewModel = opened.ViewModel;
    FakeOpenSystem openSystem = opened.OpenSystem;
    openSystem.LockBy(EditLockHolder.CliSession, TwentyToEleven);
    dialogs.AnswerConfirm(false);

    // When
    await viewModel.TakeOverCommand.ExecuteAsync(null);

    // Then
    Assert.DoesNotContain(nameof(IOpenSystem.TakeOverEditLock), openSystem.Calls);
    Assert.True(viewModel.IsReadOnly);
  }

  [Fact]
  public async Task OpeningAnotherSystem_ClosesTheOldOne()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);
    MainWindowViewModel viewModel = opened.ViewModel;
    FakeOpenSystem first = opened.OpenSystem;
    FakeSystemSessions sessions = opened.Sessions;
    string otherFolder = "/systems/other";
    sessions.PutSystem(otherFolder, new FakeOpenSystem(first.Current, otherFolder, false));
    dialogs.AnswerSystemFileToOpen(otherFolder);

    // When
    await viewModel.OpenSystemCommand.ExecuteAsync(null);

    // Then
    Assert.True(first.IsClosed);
    Assert.Equal(otherFolder, viewModel.Map!.OpenSystem.FolderPath);
  }

  // Opens a saved system with no unsaved work, through File → Open.
  private static async Task<OpenedSystem> OpenSavedSystem(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    string folderPath = "/systems/shop";
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, folderPath, false);
    sessions.PutSystem(folderPath, openSystem);
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemFileToOpen(folderPath);

    await viewModel.OpenSystemCommand.ExecuteAsync(null);
    return new OpenedSystem(viewModel, openSystem, sessions);
  }

  private sealed record OpenedSystem(MainWindowViewModel ViewModel, FakeOpenSystem OpenSystem, FakeSystemSessions Sessions);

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

  [Fact]
  public async Task Changed_WithASummary_ShowsOneToast()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ScriptedToastService toasts = new ScriptedToastService();
    MainWindowViewModel viewModel = new MainWindowViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), toasts: toasts);
    await StartShop(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    ChangeSummaryDto summary = new ChangeSummaryDto(ChangeAction.Added, ItemKind.Component, new[] { "Orders" }, 1, null, null, null, 0);

    // When
    openSystem.RaiseChanged(summary);

    // Then
    Assert.Equal(new[] { ToastWording.TextOf(summary) }, toasts.Shown);
  }

  [Fact]
  public async Task FolderChanged_ShowsTheReloadToast()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ScriptedToastService toasts = new ScriptedToastService();
    MainWindowViewModel viewModel = new MainWindowViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), toasts: toasts);
    await StartShop(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;

    // When
    openSystem.RaiseFolderChanged(openSystem.Current);

    // Then
    Assert.Equal(new[] { ToastWording.ReloadedText }, toasts.Shown);
  }

  private static async Task StartShop(MainWindowViewModel viewModel, ScriptedDialogService dialogs)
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
    return NewViewModel(dialogs, new FakeSystemSessions());
  }

  private static MainWindowViewModel NewViewModel(ScriptedDialogService dialogs, FakeSystemSessions sessions)
  {
    return new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
  }

  [Fact]
  public async Task PickCodeEditorCommand_WithNoSystemOpen_CanRunAndOpensTheDialog()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeMachineSettings settings = new FakeMachineSettings();
    MainWindowViewModel viewModel = new MainWindowViewModel(new FakeSystemSessions(), dialogs, settings, new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    dialogs.AnswerDialog(dialog => ((CodeEditorDialogViewModel)dialog).Confirm());

    // When
    bool canRun = viewModel.PickCodeEditorCommand.CanExecute(null);
    await viewModel.PickCodeEditorCommand.ExecuteAsync(null);

    // Then
    Assert.True(canRun);
    Assert.NotNull(settings.Editor);
  }

  [Fact]
  public async Task FitToViewAndResetLayout_CanRunOnlyWithASystemOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    bool couldFitWithNoSystem = viewModel.FitToViewCommand.CanExecute(null);
    bool couldResetWithNoSystem = viewModel.ResetLayoutCommand.CanExecute(null);

    // When
    await CreateSystem(viewModel, dialogs);

    // Then
    Assert.False(couldFitWithNoSystem);
    Assert.False(couldResetWithNoSystem);
    Assert.True(viewModel.FitToViewCommand.CanExecute(null));
    Assert.True(viewModel.ResetLayoutCommand.CanExecute(null));
  }

  [Fact]
  public async Task FitToViewAndResetLayout_AskTheLevelShown()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    List<MapViewRequest> requests = new List<MapViewRequest>();
    viewModel.Map!.Level.ViewRequested += (sender, request) => requests.Add(request);

    dialogs.AnswerConfirm(true);

    // When
    viewModel.FitToViewCommand.Execute(null);
    await viewModel.ResetLayoutCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { MapViewRequest.FitToView, MapViewRequest.ResetLayout }, requests);
  }

  [Fact]
  public async Task ResetLayout_AsksFirst_AndCancelLeavesTheLayout()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    List<MapViewRequest> requests = new List<MapViewRequest>();
    viewModel.Map!.Level.ViewRequested += (sender, request) => requests.Add(request);
    dialogs.AnswerConfirm(false);

    // When
    await viewModel.ResetLayoutCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { DialogText.ResetLayoutQuestion }, dialogs.ConfirmQuestionsAsked);
    Assert.Empty(requests);
  }

  [Fact]
  public async Task WhileGenerating_SaveAndEditCommandsAreDisabled()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = sessions.Created[0];
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddBuildUnit(ordersId, apiId, "Orders API", null, null, null);
    openSystem.GenerateGate = new TaskCompletionSource();

    // When
    Task run = viewModel.Map!.GenerateCode(new[] { new BuildUnitRef(ordersId, apiId) });
    bool canSaveDuring = viewModel.SaveCommand.CanExecute(null);
    bool canEditCodeLocationDuring = viewModel.EditSystemCodeLocationCommand.CanExecute(null);
    bool canOpenDuring = viewModel.OpenSystemCommand.CanExecute(null);
    bool canStartNewDuring = viewModel.NewSystemCommand.CanExecute(null);
    openSystem.GenerateGate.SetResult();
    await run;

    // Then
    Assert.False(canSaveDuring);
    Assert.False(canEditCodeLocationDuring);
    Assert.False(canOpenDuring);
    Assert.False(canStartNewDuring);
    Assert.True(viewModel.SaveCommand.CanExecute(null));
    Assert.True(viewModel.EditSystemCodeLocationCommand.CanExecute(null));
  }

  [Fact]
  public async Task GroupByFolder_TogglesTheGrouping_AndIsChecked()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    bool canGroupBeforeOpen = viewModel.GroupByFolderCommand.CanExecute(null);
    await CreateSystem(viewModel, dialogs);

    // When
    viewModel.GroupByFolderCommand.Execute(null);
    bool isCheckedAfterFirst = viewModel.IsGroupedByFolder;
    CodeGrouping afterFirst = sessions.Created[0].Current.CodeGrouping;
    viewModel.GroupByFolderCommand.Execute(null);

    // Then
    Assert.False(canGroupBeforeOpen);
    Assert.True(isCheckedAfterFirst);
    Assert.Equal(CodeGrouping.Folder, afterFirst);
    Assert.False(viewModel.IsGroupedByFolder);
    Assert.Equal(CodeGrouping.Namespace, sessions.Created[0].Current.CodeGrouping);
  }

  [Fact]
  public async Task ShowPlatformLibraries_TogglesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs, new FakeSystemSessions());
    bool canShowBeforeOpen = viewModel.ShowPlatformLibrariesCommand.CanExecute(null);
    await CreateSystem(viewModel, dialogs);

    // When
    viewModel.ShowPlatformLibrariesCommand.Execute(null);
    bool isShownAfterFirst = viewModel.IsShowingPlatformLibraries;
    viewModel.ShowPlatformLibrariesCommand.Execute(null);

    // Then
    Assert.False(canShowBeforeOpen);
    Assert.True(isShownAfterFirst);
    Assert.False(viewModel.IsShowingPlatformLibraries);
    Assert.False(viewModel.Map!.ShowsPlatformLibraries);
  }

  [Fact]
  public async Task RefreshAllCode_RunsAndShowsProblems()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = sessions.Created[0];
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddBuildUnit(ordersId, apiId, "Orders API", null, null, null);
    openSystem.FailGenerateWith(new BuildUnitRef(ordersId, apiId), "Not restored.");

    // When
    await viewModel.RefreshAllCodeCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(1, openSystem.RefreshAllCount);
    string error = Assert.Single(dialogs.ErrorsShown);
    Assert.Contains("Orders API", error);
    Assert.Contains("Not restored.", error);
  }

  [Fact]
  public void RefreshAllCode_NoSystemOpen_IsDisabled()
  {
    // Given
    MainWindowViewModel viewModel = NewViewModel(new ScriptedDialogService());

    // When
    bool canRefresh = viewModel.RefreshAllCodeCommand.CanExecute(null);

    // Then
    Assert.False(canRefresh);
  }

  [Fact]
  public async Task Find_PickingAnItem_JumpsToItFromTheLevelShown()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs, new FakeSystemSessions());
    bool canFindBeforeOpen = viewModel.FindCommand.CanExecute(null);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.ScriptFind(new FoundItemDto("Orders", "«component»", Array.Empty<string>(), FoundPlace.CurrentLevel, null, ordersId, null));
    dialogs.AnswerDialog(dialogViewModel =>
    {
      FindDialogViewModel find = (FindDialogViewModel)dialogViewModel;
      find.SearchText = "ord";
      find.Pick(find.Results[0]);
      return true;
    });

    // When
    await viewModel.FindCommand.ExecuteAsync(null);

    // Then
    Assert.False(canFindBeforeOpen);
    Assert.Null(openSystem.FindRequests[^1].Scope);
    Assert.Equal("orders", viewModel.Map.Level.Selection.SingleBox?.Key);
  }

  [Fact]
  public async Task Layout_IsTopToBottomAtFirst_AndLeftToRightSwitchesItOnceConfirmed()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs, new FakeSystemSessions());
    bool canSwitchBeforeOpen = viewModel.LayOutLeftToRightCommand.CanExecute(null);
    await CreateSystem(viewModel, dialogs);
    bool isTopToBottomAtFirst = viewModel.IsLayingOutTopToBottom && !viewModel.IsLayingOutLeftToRight;
    dialogs.AnswerConfirm(true);

    // When
    await viewModel.LayOutLeftToRightCommand.ExecuteAsync(null);

    // Then
    Assert.False(canSwitchBeforeOpen);
    Assert.True(isTopToBottomAtFirst);
    Assert.Equal(new[] { DialogText.ChangeLayoutQuestion }, dialogs.ConfirmQuestionsAsked);
    Assert.True(viewModel.IsLayingOutLeftToRight);
    Assert.False(viewModel.IsLayingOutTopToBottom);
    Assert.Equal(LayoutOrientation.LeftToRight, viewModel.Map!.LayoutOrientation);
  }

  [Fact]
  public async Task Layout_SwitchNotConfirmed_KeepsTheLayoutAndItsCheck()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs, new FakeSystemSessions());
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerConfirm(false);
    List<string?> changed = new List<string?>();
    viewModel.PropertyChanged += (sender, args) => changed.Add(args.PropertyName);

    // When
    await viewModel.LayOutLeftToRightCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(LayoutOrientation.TopToBottom, viewModel.Map!.LayoutOrientation);
    Assert.True(viewModel.IsLayingOutTopToBottom);
    Assert.Contains(nameof(MainWindowViewModel.IsLayingOutLeftToRight), changed);
  }

  [Fact]
  public async Task Layout_PickingTheOneAlreadyUsed_AsksNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs, new FakeSystemSessions());
    await CreateSystem(viewModel, dialogs);

    // When
    await viewModel.LayOutTopToBottomCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Equal(LayoutOrientation.TopToBottom, viewModel.Map!.LayoutOrientation);
  }

  [Fact]
  public async Task ShowOtherBuildUnits_TogglesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs, new FakeSystemSessions());
    bool canToggleBeforeOpen = viewModel.ShowOtherBuildUnitsCommand.CanExecute(null);
    await CreateSystem(viewModel, dialogs);
    bool isShownAtFirst = viewModel.IsShowingOtherBuildUnits;

    // When
    viewModel.ShowOtherBuildUnitsCommand.Execute(null);

    // Then
    Assert.False(canToggleBeforeOpen);
    Assert.True(isShownAtFirst);
    Assert.False(viewModel.IsShowingOtherBuildUnits);
    Assert.False(viewModel.Map!.ShowsOtherBuildUnits);
  }

  [Fact]
  public async Task ShowExternalPackages_TogglesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewViewModel(dialogs, new FakeSystemSessions());
    bool canToggleBeforeOpen = viewModel.ShowExternalPackagesCommand.CanExecute(null);
    await CreateSystem(viewModel, dialogs);
    bool isShownAtFirst = viewModel.IsShowingExternalPackages;

    // When
    viewModel.ShowExternalPackagesCommand.Execute(null);

    // Then
    Assert.False(canToggleBeforeOpen);
    Assert.True(isShownAtFirst);
    Assert.False(viewModel.IsShowingExternalPackages);
    Assert.False(viewModel.Map!.ShowsExternalPackages);
  }
}
