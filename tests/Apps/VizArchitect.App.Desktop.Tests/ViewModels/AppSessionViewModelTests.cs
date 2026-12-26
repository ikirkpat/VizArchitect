using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class AppSessionViewModelTests
{
  private static readonly DateTimeOffset TwentyToEleven = new DateTime(2026, 11, 30, 10, 42, 0, DateTimeKind.Local);

  [Fact]
  public void WithNoSystemOpen_TitleIsAppNameAndSaveCannotExecute()
  {
    // When
    AppSessionViewModel viewModel = NewViewModel(new ScriptedDialogService());

    // Then
    Assert.Equal(WindowText.AppName, viewModel.Title);
    Assert.Null(viewModel.Primary.Map);
    Assert.False(viewModel.SaveCommand.CanExecute(null));
  }

  [Fact]
  public async Task NewSystem_WhenConfirmed_OpensTheSystemWithAStarredTitle()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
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
    Assert.NotNull(viewModel.Primary.Map);
    Assert.True(viewModel.SaveCommand.CanExecute(null));
  }

  [Fact]
  public async Task NewSystem_WhenCancelled_KeepsNoSystemOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    dialogs.AnswerDialog(dialogViewModel => false);

    // When
    await viewModel.NewSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Null(viewModel.Primary.Map);
    Assert.Equal(WindowText.AppName, viewModel.Title);
  }

  [Fact]
  public async Task Save_FirstTime_AsksForAFolderChecksItThenSaves_AndTheStarGoes()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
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
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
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
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerFolderToSave(null);

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.DoesNotContain(nameof(IOpenSystem.Save), sessions.Created[0].Calls);
    Assert.True(viewModel.Primary.Map!.OpenSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task Save_WhenTheStoreFails_ShowsTheErrorAndKeepsTheStar()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    string failure = "Disk full";
    sessions.Created[0].FailSaveWith(new IOException(failure));
    dialogs.AnswerFolderToSave("/systems/shop");

    // When
    await viewModel.SaveCommand.ExecuteAsync(null);

    // Then
    Assert.Contains(failure, Assert.Single(dialogs.ErrorsShown));
    Assert.StartsWith(WindowText.UnsavedMark, viewModel.Title);
    Assert.False(viewModel.Primary.Map!.Activity.IsBusy);
  }

  [Fact]
  public async Task Save_SecondTime_DoesNotAskForAFolder()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerFolderToSave("/systems/shop");
    await viewModel.SaveCommand.ExecuteAsync(null);
    viewModel.Primary.Map!.OpenSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);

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
    AppSessionViewModel viewModel = NewViewModel(dialogs);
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
  public async Task OpenFile_ShowsTheLoadedSystemWithoutAStar()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    string folderPath = "/systems/shop";
    string name = "Shop";
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), name, null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    sessions.PutSystem(folderPath + "/shop.vas", new FakeOpenSystem(saved, folderPath, false));
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemOrPlanFileToOpen(folderPath + "/shop.vas");

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(folderPath, viewModel.Primary.Map!.OpenSystem.FolderPath);
    Assert.Equal(name + WindowText.TitleSeparator + WindowText.AppName, viewModel.Title);
  }

  [Fact]
  public async Task OpenFile_WhenTheFolderIsNotASystem_ShowsTheErrorAndKeepsWhatWasOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    string problem = "This folder isn't a system folder.";
    sessions.FailOpenWith(new SystemFolderException(problem));
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemOrPlanFileToOpen("/somewhere/else/else.vas");

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { problem }, dialogs.ErrorsShown);
    Assert.Null(viewModel.Primary.Map);
  }

  [Fact]
  public async Task OpenFile_PickedSystemFile_OpensThatFile()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    sessions.PutSystem("/s/shop.vas", new FakeOpenSystem(saved, "/s", false));
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemOrPlanFileToOpen("/s/shop.vas");

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("/s", viewModel.Primary.Map!.OpenSystem.FolderPath);
  }

  [Fact]
  public async Task OpenFile_PicksFromSystemAndPlanFiles()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    sessions.PutSystem("/s/shop.vas", new FakeOpenSystem(saved, "/s", false));
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemOrPlanFileToOpen("/s/shop.vas");

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("/s", viewModel.Primary.Map!.OpenSystem.FolderPath);
  }

  [Fact]
  public async Task OpenFile_OtherKindOfFile_ShowsWhyAndOpensNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    dialogs.AnswerSystemOrPlanFileToOpen("/notes/readme.txt");

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    string expected = string.Format(DialogText.NotSystemOrPlanFileFormat, "readme.txt");
    Assert.Equal(new[] { expected }, dialogs.ErrorsShown);
    Assert.Null(viewModel.Primary.Map);
  }

  [Fact]
  public async Task OpenFile_PlanFileWithNoSystemOpen_AsksWhichSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile("/archive/refunds.vap", new PlanFileDto("/s/shop.vas", ItemId.Parse("refunds"), "Refunds", true));
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemOrPlanFileToOpen("/archive/refunds.vap");
    object? shown = null;
    dialogs.AnswerDialog(dialog =>
    {
      shown = dialog;
      return false;
    });

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.IsType<PlanSystemDialogViewModel>(shown);
    Assert.Null(viewModel.Primary.Map);
  }

  [Fact]
  public async Task OpenFile_WhileItOpens_ShowsOpeningWithTheSystemsName()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Online Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    sessions.PutSystem("/s/shop.vas", new FakeOpenSystem(saved, "/s", false));
    sessions.HoldOpens();
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemOrPlanFileToOpen("/s/shop.vas");

    // When
    Task opening = viewModel.OpenFileCommand.ExecuteAsync(null);
    bool wasOpening = viewModel.IsOpening;
    string openingText = viewModel.OpeningText;
    sessions.ReleaseOpens();
    await opening;

    // Then
    Assert.True(wasOpening);
    Assert.Equal("Opening Online Shop…", openingText);
    Assert.False(viewModel.IsOpening);
    Assert.NotNull(viewModel.Primary.Map);
  }

  [Fact]
  public async Task OpenFile_WhenItFails_EndsTheOpeningState()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.FailOpenWith(new SystemFolderException("This folder isn't a system folder: it has no .vas system file."));
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemOrPlanFileToOpen("/s/shop.vas");

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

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
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    sessions.PutSystem("/s/shop.vas", new FakeOpenSystem(saved, "/s", false));
    AppSessionViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "/s/shop.vas");

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Equal("/s", viewModel.Primary.Map!.OpenSystem.FolderPath);
    Assert.Equal("Shop" + WindowText.TitleSeparator + WindowText.AppName, viewModel.Title);
  }

  [Fact]
  public async Task Start_LoadsSavedModeForNewWindows()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    sessions.PutSystem("/s/shop.vas", new FakeOpenSystem(saved, "/s", false));
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.Mode = ChangeListViewMode.Structured;
    AppSessionViewModel viewModel = new AppSessionViewModel(sessions, dialogs, settings, new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "/s/shop.vas");

    // When
    await viewModel.OpenStartupFile();
    ChangeListViewMode primaryMode = viewModel.Primary.Map!.PlanChanges.ViewMode;
    await viewModel.Primary.Map.PlanChanges.PickModeCommand.ExecuteAsync(ChangeListViewMode.Compact);
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);

    // Then
    Assert.Equal(ChangeListViewMode.Structured, primaryMode);
    Assert.Equal(ChangeListViewMode.Compact, viewModel.Windows[1].Map!.PlanChanges.ViewMode);
    Assert.Equal(ChangeListViewMode.Compact, settings.Mode);
  }

  [Fact]
  public async Task OpenStartupFile_WhenCoreRefuses_ShowsTheErrorAndStaysEmpty()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    string problem = "notes.txt isn't a system file: system files end in .vas.";
    sessions.FailOpenWith(new SystemFolderException(problem));
    AppSessionViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "notes.txt");

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Equal(new[] { problem }, dialogs.ErrorsShown);
    Assert.Null(viewModel.Primary.Map);
  }

  [Fact]
  public async Task OpenStartupFile_APlanFile_AsksWhichSystemThenOpensThePlanFile()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    ItemId planId = ItemId.Parse("add-payments");
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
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
    AppSessionViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "/s/plans/add-payments.vap");

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Equal(("Add payments", "/s/shop.vas"), (asked?.PlanTitle, asked?.SystemFilePath));
    Assert.Equal("/s", viewModel.Primary.Map!.OpenSystem.FolderPath);
    Assert.Equal(planId, viewModel.Primary.Map.OpenSystem.OpenPlanId);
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
    AppSessionViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "/s/plans/add-payments.vap");

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Null(viewModel.Primary.Map);
    Assert.Empty(dialogs.ErrorsShown);
  }

  [Fact]
  public async Task OpenStartupFile_WithAPlanFileThatCannotBeRead_ShowsTheErrorAndStaysEmpty()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    AppSessionViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), "/s/plans/gone.vap");

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Equal(new[] { "There's no plan file /s/plans/gone.vap." }, dialogs.ErrorsShown);
    Assert.Null(viewModel.Primary.Map);
  }

  [Fact]
  public async Task OpenStartupFile_WithoutOne_OpensNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);

    // When
    await viewModel.OpenStartupFile();

    // Then
    Assert.Null(viewModel.Primary.Map);
    Assert.Empty(sessions.OpenedEditorIds);
  }

  [Fact]
  public async Task OpenFile_WhenTheFolderCannotBeRead_ShowsTheErrorAndKeepsWhatWasOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    string problem = "Access to the path is denied.";
    sessions.FailOpenWith(new IOException(problem));
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemOrPlanFileToOpen("/locked/shop/shop.vas");

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Contains(problem, Assert.Single(dialogs.ErrorsShown));
    Assert.Null(viewModel.Primary.Map);
  }

  [Fact]
  public async Task OpenFile_WhenPickingIsCancelled_ChangesNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    dialogs.AnswerSystemOrPlanFileToOpen(null);

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Null(viewModel.Primary.Map);
    Assert.Empty(dialogs.ErrorsShown);
  }

  [Fact]
  public async Task NewSystem_WithUnsavedWork_Cancel_KeepsTheCurrentSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    SystemMapViewModel currentMap = viewModel.Primary.Map!;
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);

    // When
    await viewModel.NewSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Same(currentMap, viewModel.Primary.Map);
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
  }

  [Fact]
  public async Task OpenFile_WithUnsavedWork_Cancel_KeepsTheCurrentSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    SystemMapViewModel currentMap = viewModel.Primary.Map!;
    dialogs.AnswerSystemOrPlanFileToOpen("/systems/other/other.vas");
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Same(currentMap, viewModel.Primary.Map);
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
  }

  [Fact]
  public async Task OpenFile_BackedOutOfPicker_DoesNotAskAboutUnsavedWork()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    SystemMapViewModel currentMap = viewModel.Primary.Map!;
    dialogs.AnswerSystemOrPlanFileToOpen(null);

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Same(currentMap, viewModel.Primary.Map);
    Assert.Equal(0, dialogs.UnsavedQuestionsAsked);
  }

  [Fact]
  public async Task OpenFile_SystemFileWithUnsavedWork_AsksThenOpensIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    SystemDto saved = new SystemDto(ItemId.Parse("other"), "Other", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    sessions.PutSystem("/systems/other/other.vas", new FakeOpenSystem(saved, "/systems/other", false));
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerSystemOrPlanFileToOpen("/systems/other/other.vas");
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.Equal("/systems/other", viewModel.Primary.Map!.OpenSystem.FolderPath);
  }

  [Fact]
  public async Task OpenHandedOverFile_SystemFileWithUnsavedWork_AsksThenOpensIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    SystemDto saved = new SystemDto(ItemId.Parse("other"), "Other", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    sessions.PutSystem("/systems/other/other.vas", new FakeOpenSystem(saved, "/systems/other", false));
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);
    int frontRequests = 0;
    viewModel.BringToFrontRequested += (sender, args) => frontRequests++;

    // When
    viewModel.OpenHandedOverFile("/systems/other/other.vas");
    await viewModel.HandedOverWork;

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.Equal("/systems/other", viewModel.Primary.Map!.OpenSystem.FolderPath);
    Assert.Equal(1, frontRequests);
  }

  [Fact]
  public async Task OpenHandedOverFile_OtherKindOfFile_ShowsWhyAndOpensNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);

    // When
    viewModel.OpenHandedOverFile("/notes/readme.txt");
    await viewModel.HandedOverWork;

    // Then
    string expected = string.Format(DialogText.NotSystemOrPlanFileFormat, "readme.txt");
    Assert.Equal(new[] { expected }, dialogs.ErrorsShown);
    Assert.Null(viewModel.Primary.Map);
  }

  [Fact]
  public async Task ConfirmClose_WithUnsavedWork_Cancel_ReturnsFalse()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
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
    AppSessionViewModel viewModel = NewViewModel(dialogs);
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
    AppSessionViewModel viewModel = NewViewModel(dialogs);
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
    AppSessionViewModel viewModel = NewViewModel(dialogs);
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
    Assert.Equal(codePath, viewModel.Primary.Map!.OpenSystem.CodeLocation);
  }

  [Fact]
  public async Task WhenAnotherAppHoldsTheLock_IsReadOnlyAndTheBannerNamesItAndSince()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);
    AppSessionViewModel viewModel = opened.ViewModel;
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
    AppSessionViewModel viewModel = opened.ViewModel;
    FakeOpenSystem openSystem = opened.OpenSystem;

    // When
    openSystem.LockBy(EditLockHolder.Desktop, TwentyToEleven);

    // Then
    Assert.False(viewModel.EditSystemCodeLocationCommand.CanExecute(null));
    Assert.False(viewModel.RefreshAllCodeCommand.CanExecute(null));
    Assert.True(viewModel.Primary.GroupByFolderCommand.CanExecute(null));
    Assert.False(viewModel.Primary.Map!.EditSystemDetailsCommand.CanExecute(null));
    Assert.False(viewModel.IsTakeOverShown);
    Assert.True(viewModel.Primary.FindCommand.CanExecute(null));
    Assert.True(viewModel.Primary.FitToViewCommand.CanExecute(null));
    Assert.True(viewModel.Primary.ShowExternalPackagesCommand.CanExecute(null));
    Assert.True(viewModel.OpenFileCommand.CanExecute(null));
  }

  [Fact]
  public async Task TakeOver_AsksFirst_ThenTakesOverTheSession()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);
    AppSessionViewModel viewModel = opened.ViewModel;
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
    AppSessionViewModel viewModel = opened.ViewModel;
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
    AppSessionViewModel viewModel = opened.ViewModel;
    FakeOpenSystem first = opened.OpenSystem;
    FakeSystemSessions sessions = opened.Sessions;
    string otherFolder = "/systems/other";
    sessions.PutSystem(otherFolder + "/other.vas", new FakeOpenSystem(first.Current, otherFolder, false));
    dialogs.AnswerSystemOrPlanFileToOpen(otherFolder + "/other.vas");

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.True(first.IsClosed);
    Assert.Equal(otherFolder, viewModel.Primary.Map!.OpenSystem.FolderPath);
  }

  [Fact]
  public async Task Save_CodeArtifactsMoving_AsksAndSavesWithTheAnswer()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);
    CodeArtifactsMoveDto move = new CodeArtifactsMoveDto("/artifacts/shop", "/systems/shop", true);
    opened.OpenSystem.PendingMove = move;
    dialogs.AnswerCodeArtifactsCarryOver(CodeArtifactsCarryOver.Move);

    // When
    bool isSaved = await opened.ViewModel.SaveOpenSystem();

    // Then
    Assert.True(isSaved);
    CodeArtifactsCarryOverQuestion expected = new CodeArtifactsCarryOverQuestion("/artifacts/shop", DialogText.CodeArtifactsInSystemFiles);
    Assert.Equal(new[] { expected }, dialogs.CodeArtifactsCarryOversAsked);
    Assert.Equal(CodeArtifactsCarryOver.Move, opened.OpenSystem.LastCarryOver);
  }

  [Fact]
  public async Task Save_CodeArtifactsMoving_CancelKeepsTheUnsavedWork()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);
    opened.OpenSystem.PendingMove = new CodeArtifactsMoveDto("/artifacts/shop", "/systems/shop", true);
    dialogs.AnswerCodeArtifactsCarryOver(null);

    // When
    bool isSaved = await opened.ViewModel.SaveOpenSystem();

    // Then
    Assert.False(isSaved);
    Assert.DoesNotContain(nameof(IOpenSystem.Save), opened.OpenSystem.Calls);
  }

  [Fact]
  public async Task Save_CodeArtifactsMovingFromAnEmptyPlace_DoesNotAsk()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);
    opened.OpenSystem.PendingMove = new CodeArtifactsMoveDto("/artifacts/shop", "/systems/shop", false);

    // When
    bool isSaved = await opened.ViewModel.SaveOpenSystem();

    // Then
    Assert.True(isSaved);
    Assert.Empty(dialogs.CodeArtifactsCarryOversAsked);
    Assert.Equal(CodeArtifactsCarryOver.Leave, opened.OpenSystem.LastCarryOver);
  }

  [Fact]
  public async Task Save_NothingMoving_DoesNotAsk()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenedSystem opened = await OpenSavedSystem(dialogs);

    // When
    bool isSaved = await opened.ViewModel.SaveOpenSystem();

    // Then
    Assert.True(isSaved);
    Assert.Empty(dialogs.CodeArtifactsCarryOversAsked);
  }

  [Fact]
  public async Task ShowCodeArtifacts_NoSystemOpen_ShowsTheDialog()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.CodeArtifactsFolderEntries.Add(new CodeArtifactsFolderDto("/systems/shop/shop.vas", "/artifacts/shop", 512, true));
    AppSessionViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, settings, new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    int entriesShown = 0;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      entriesShown = ((CodeArtifactsDialogViewModel)dialogViewModel).Entries.Count;
      return Task.FromResult(false);
    });

    // When
    await viewModel.ShowCodeArtifactsCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(1, entriesShown);
  }

  [Fact]
  public async Task ShowCodeArtifacts_ListCannotBeRead_ShowsWhy()
  {
    // Given
    string reason = "code-artifacts-folders.json can't be read.";
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.FailNextReadWith(new IOException(reason));
    AppSessionViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, settings, new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());

    // When
    await viewModel.ShowCodeArtifactsCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { reason }, dialogs.ErrorsShown);
  }

  // Opens a saved system with no unsaved work, through File → Open.
  private static async Task<OpenedSystem> OpenSavedSystem(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    string folderPath = "/systems/shop";
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, folderPath, false);
    sessions.PutSystem(folderPath + "/shop.vas", openSystem);
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    dialogs.AnswerSystemOrPlanFileToOpen(folderPath + "/shop.vas");

    await viewModel.OpenFileCommand.ExecuteAsync(null);
    return new OpenedSystem(viewModel, openSystem, sessions);
  }

  private sealed record OpenedSystem(AppSessionViewModel ViewModel, FakeOpenSystem OpenSystem, FakeSystemSessions Sessions);

  [Fact]
  public async Task OpenWindow_AddsSecondaryWindowWithOneTabOnPlace()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    ItemId ordersId = ItemId.Parse("orders");
    viewModel.Primary.Map!.OpenSystem.AddComponent(ordersId, "Orders", null);

    // When
    MapPlace ordersPlace = MapPlace.ForComponent(ordersId);
    viewModel.OpenWindow(viewModel.Primary, ordersPlace);
    MainWindowViewModel opened = viewModel.Windows[^1];

    // Then
    Assert.Equal(new[] { viewModel.Primary, opened }, viewModel.Windows);
    Assert.False(opened.IsPrimary);
    Assert.NotSame(viewModel.Primary.Map, opened.Map);
    Assert.Same(viewModel.Primary.Map.OpenSystem, opened.Map!.OpenSystem);
    Assert.Single(opened.Map.Tabs.Tabs);
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(opened.Map.Level);
    Assert.Equal(ordersId, level.ComponentId);
    Assert.IsType<SystemLevelViewModel>(viewModel.Primary.Map.Level);
  }

  [Fact]
  public async Task OpenWindow_CopiesSourceTabsHistory()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    SystemMapViewModel source = viewModel.Primary.Map!;
    ItemId ordersId = ItemId.Parse("orders");
    source.OpenSystem.AddComponent(ordersId, "Orders", null);
    source.OpenComponent(ordersId);

    // When
    viewModel.OpenWindow(viewModel.Primary, MapPlace.World);
    MainWindowViewModel opened = viewModel.Windows[^1];

    // Then
    SystemMapViewModel map = opened.Map!;
    Assert.IsType<WorldLevelViewModel>(map.Level);
    Assert.Equal(source.BackPlaces.Count + 1, map.BackPlaces.Count);
    map.GoBackCommand.Execute(null);
    ComponentLevelViewModel back = Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.NotSame(source.Level, back);
    Assert.Equal(1, source.BackPlaces.Count);
  }

  [Fact]
  public async Task OpenWindow_RaisesWindowOpened()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    List<MainWindowViewModel> opened = new List<MainWindowViewModel>();
    viewModel.WindowOpened += (sender, args) => opened.Add(args.Window);

    // When
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    MainWindowViewModel window = viewModel.Windows[^1];

    // Then
    Assert.Same(window, Assert.Single(opened));
  }

  [Fact]
  public async Task CloseWindow_Secondary_RemovesOnlyItAndNeverAsks()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Primary.Map!.OpenSystem;
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Windows[^1];
    List<MainWindowViewModel> closed = new List<MainWindowViewModel>();
    viewModel.WindowClosed += (sender, window) => closed.Add(window);

    // When
    viewModel.CloseWindow(secondary);

    // Then
    Assert.Equal(new[] { viewModel.Primary }, viewModel.Windows);
    Assert.Same(secondary, Assert.Single(closed));
    Assert.Equal(0, dialogs.UnsavedQuestionsAsked);
    Assert.False(openSystem.IsClosed);
    Assert.True(secondary.Map!.Level.IsClosed);
  }

  [Fact]
  public async Task ConfirmExit_Cancel_KeepsEveryWindow()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Primary.Map!.OpenSystem;
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);
    int closeRequests = 0;
    viewModel.CloseRequested += (sender, args) => closeRequests++;

    // When
    await viewModel.ConfirmExit();

    // Then
    Assert.Equal(0, closeRequests);
    Assert.Equal(2, viewModel.Windows.Count);
    Assert.False(openSystem.IsClosed);
  }

  [Fact]
  public async Task ConfirmExit_Discard_ClosesEveryWindowAndTheSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Primary.Map!.OpenSystem;
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);
    int closeRequests = 0;
    viewModel.CloseRequested += (sender, args) => closeRequests++;

    // When
    await viewModel.ConfirmExit();

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.Equal(1, closeRequests);
    Assert.True(openSystem.IsClosed);
  }

  [Fact]
  public async Task CloseWindowCommand_InSecondary_ClosesOnlyIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Windows[^1];

    // When
    secondary.CloseWindowCommand.Execute(null);

    // Then
    Assert.Equal(new[] { viewModel.Primary }, viewModel.Windows);
    Assert.Equal(0, dialogs.UnsavedQuestionsAsked);
  }

  [Fact]
  public async Task CloseTab_LastTabInSecondary_ClosesOnlyIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Windows[^1];

    // When
    secondary.CloseTabCommand.Execute(null);

    // Then
    Assert.Equal(new[] { viewModel.Primary }, viewModel.Windows);
    Assert.Equal(0, dialogs.UnsavedQuestionsAsked);
  }

  [Fact]
  public async Task NewSystem_ClosesSecondaryWindows_PrimaryHasOneTab()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    SystemMapViewModel firstMap = viewModel.Primary.Map!;
    firstMap.Grouping = CodeGrouping.Folder;
    firstMap.Navigator.Open(MapPlace.World, OpenWay.NewTabInFront);
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Windows[^1];
    List<MainWindowViewModel> closed = new List<MainWindowViewModel>();
    viewModel.WindowClosed += (sender, window) => closed.Add(window);
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);

    // When
    await CreateSystem(viewModel, dialogs);

    // Then
    Assert.Equal(new[] { viewModel.Primary }, viewModel.Windows);
    Assert.Same(secondary, Assert.Single(closed));
    SystemMapViewModel map = viewModel.Primary.Map!;
    Assert.NotSame(firstMap, map);
    Assert.Single(map.Tabs.Tabs);
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.Equal(map.OpenSystem.Current.StartingGrouping, map.Grouping);
  }

  [Fact]
  public async Task NewSystem_Cancelled_KeepsWindows()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    SystemMapViewModel firstMap = viewModel.Primary.Map!;
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);

    // When
    await viewModel.NewSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(2, viewModel.Windows.Count);
    Assert.Same(firstMap, viewModel.Primary.Map);
  }

  [Fact]
  public async Task SplitToNewWindow_MovesTabWithItsHistory_CopiesSourceView()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    SystemMapViewModel source = viewModel.Primary.Map!;
    ItemId ordersId = ItemId.Parse("orders");
    source.OpenSystem.AddComponent(ordersId, "Orders", null);
    source.Grouping = CodeGrouping.Folder;
    source.Navigator.OpenCurrent(OpenWay.NewTabInFront);
    source.OpenComponent(ordersId);
    MapTabViewModel moved = source.Tabs.Active;
    MapTabViewModel kept = source.Tabs.Tabs[0];

    // When
    MainWindowViewModel? opened = viewModel.SplitToNewWindow(moved, viewModel.Primary);

    // Then
    Assert.NotNull(opened);
    Assert.Same(kept, Assert.Single(source.Tabs.Tabs));
    SystemMapViewModel map = opened!.Map!;
    MapTabViewModel tab = Assert.Single(map.Tabs.Tabs);
    ComponentLevelViewModel shown = Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.Equal(ordersId, shown.ComponentId);
    Assert.Equal("Orders", tab.Name);
    Assert.Equal(CodeGrouping.Folder, map.Grouping);
    map.GoBackCommand.Execute(null);
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.NotSame(source.Level, map.Level);
  }

  [Fact]
  public async Task SplitToNewWindow_LastTabOfPrimary_IsRefused()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    MapTabViewModel only = viewModel.Primary.Map!.Tabs.Active;

    // When
    MainWindowViewModel? opened = viewModel.SplitToNewWindow(only, viewModel.Primary);

    // Then
    Assert.Null(opened);
    Assert.Single(viewModel.Windows);
    Assert.Same(only, Assert.Single(viewModel.Primary.Map!.Tabs.Tabs));
  }

  [Fact]
  public async Task JoinTab_IntoOtherWindow_TakesThatWindowsView_ClosesEmptiedSecondary()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    ItemId ordersId = ItemId.Parse("orders");
    viewModel.Primary.Map!.OpenSystem.AddComponent(ordersId, "Orders", null);
    MapPlace ordersPlace = MapPlace.ForComponent(ordersId);
    viewModel.OpenWindow(viewModel.Primary, ordersPlace);
    MainWindowViewModel secondary = viewModel.Windows[^1];
    secondary.Map!.Grouping = CodeGrouping.Folder;
    MapTabViewModel moved = secondary.Map.Tabs.Active;
    SystemMapViewModel target = viewModel.Primary.Map;
    MapTabViewModel targetsTab = target.Tabs.Active;

    // When
    viewModel.JoinTab(moved, secondary, viewModel.Primary, 1);

    // Then
    Assert.Equal(new[] { viewModel.Primary }, viewModel.Windows);
    Assert.Equal(2, target.Tabs.Tabs.Count);
    Assert.Same(targetsTab, target.Tabs.Tabs[0]);
    Assert.Same(target.Tabs.Tabs[1], target.Tabs.Active);
    ComponentLevelViewModel shown = Assert.IsType<ComponentLevelViewModel>(target.Level);
    Assert.Equal(ordersId, shown.ComponentId);
    Assert.Equal(CodeGrouping.Namespace, target.Grouping);
  }

  [Fact]
  public async Task JoinTab_FromWindowWithOtherTabs_KeepsThatWindow()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = NewViewModel(dialogs);
    await CreateSystem(viewModel, dialogs);
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Windows[^1];
    secondary.Map!.Navigator.Open(MapPlace.World, OpenWay.NewTabInFront);
    MapTabViewModel moved = secondary.Map.Tabs.Active;

    // When
    viewModel.JoinTab(moved, secondary, viewModel.Primary, 0);

    // Then
    Assert.Equal(2, viewModel.Windows.Count);
    Assert.Single(secondary.Map.Tabs.Tabs);
    Assert.IsType<SystemLevelViewModel>(secondary.Map.Level);
    Assert.IsType<WorldLevelViewModel>(viewModel.Primary.Map!.Level);
    Assert.Equal(2, viewModel.Primary.Map.Tabs.Tabs.Count);
  }

  /// <summary>Creates and opens a new unsaved system named Shop through File → New.</summary>
  internal static async Task CreateSystem(AppSessionViewModel viewModel, ScriptedDialogService dialogs)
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
    AppSessionViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), toasts: toasts);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Primary.Map!.OpenSystem;
    ChangeSummaryDto summary = OrdersAddedSummary();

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
    AppSessionViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), toasts: toasts);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Primary.Map!.OpenSystem;

    // When
    openSystem.RaiseFolderChanged(openSystem.Current);

    // Then
    Assert.Equal(new[] { ToastWording.ReloadedText }, toasts.Shown);
  }

  [Fact]
  public async Task Changed_ToastShowsInWindowThatStartedTheWrite()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ScriptedToastService primaryToasts = new ScriptedToastService();
    ScriptedToastService secondaryToasts = new ScriptedToastService();
    AppSessionViewModel viewModel = NewViewModel(dialogs, primaryToasts, secondaryToasts);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Primary.Map!.OpenSystem;
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Windows[^1];
    ChangeSummaryDto summary = OrdersAddedSummary();

    // When
    await secondary.Map!.Activity.WriteInBackground(() => openSystem.RaiseChanged(summary));

    // Then
    Assert.Equal(new[] { ToastWording.TextOf(summary) }, secondaryToasts.Shown);
    Assert.Empty(primaryToasts.Shown);
  }

  [Fact]
  public async Task FolderChanged_ToastShowsInActiveWindow()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ScriptedToastService primaryToasts = new ScriptedToastService();
    ScriptedToastService secondaryToasts = new ScriptedToastService();
    AppSessionViewModel viewModel = NewViewModel(dialogs, primaryToasts, secondaryToasts);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Primary.Map!.OpenSystem;
    viewModel.OpenWindow(viewModel.Primary, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Windows[^1];
    secondary.NoteActivated();

    // When
    openSystem.RaiseFolderChanged(openSystem.Current);

    // Then
    Assert.Equal(new[] { ToastWording.ReloadedText }, secondaryToasts.Shown);
    Assert.Empty(primaryToasts.Shown);
  }

  /// <summary>Makes a session with no system open that asks the given dialogs.</summary>
  internal static AppSessionViewModel NewViewModel(ScriptedDialogService dialogs)
  {
    return NewViewModel(dialogs, new FakeSystemSessions());
  }

  /// <summary>Makes a session with no system open that asks the given dialogs and opens systems through the given sessions.</summary>
  internal static AppSessionViewModel NewViewModel(ScriptedDialogService dialogs, FakeSystemSessions sessions)
  {
    return new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
  }

  // A session that shows the primary window's toasts in one service and every other window's in another.
  private static AppSessionViewModel NewViewModel(ScriptedDialogService dialogs, ScriptedToastService primaryToasts, ScriptedToastService secondaryToasts)
  {
    return new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), toasts: primaryToasts, toastsForWindow: window => secondaryToasts);
  }

  private static ChangeSummaryDto OrdersAddedSummary()
  {
    string[] names = new[] { "Orders" };

    return new ChangeSummaryDto(ChangeAction.Added, ItemKind.Component, names, 1, null, null, null, 0);
  }

  [Fact]
  public async Task PickCodeEditorCommand_WithNoSystemOpen_CanRunAndOpensTheDialog()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeMachineSettings settings = new FakeMachineSettings();
    AppSessionViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, settings, new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    dialogs.AnswerDialog(dialog => ((CodeEditorDialogViewModel)dialog).Confirm());

    // When
    bool canRun = viewModel.PickCodeEditorCommand.CanExecute(null);
    await viewModel.PickCodeEditorCommand.ExecuteAsync(null);

    // Then
    Assert.True(canRun);
    Assert.NotNull(settings.Editor);
  }

  [Fact]
  public async Task WhileGenerating_SaveAndEditCommandsAreDisabled()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
    await CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = sessions.Created[0];
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddBuildUnit(ordersId, apiId, "Orders API", null, null, null);
    openSystem.GenerateGate = new TaskCompletionSource();

    // When
    Task run = viewModel.Primary.Map!.GenerateCode(new[] { new BuildUnitRef(ordersId, apiId) });
    bool canSaveDuring = viewModel.SaveCommand.CanExecute(null);
    bool canEditCodeLocationDuring = viewModel.EditSystemCodeLocationCommand.CanExecute(null);
    bool canOpenDuring = viewModel.OpenFileCommand.CanExecute(null);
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
  public async Task RefreshAllCode_RunsAndShowsProblems()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    AppSessionViewModel viewModel = NewViewModel(dialogs, sessions);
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
    AppSessionViewModel viewModel = NewViewModel(new ScriptedDialogService());

    // When
    bool canRefresh = viewModel.RefreshAllCodeCommand.CanExecute(null);

    // Then
    Assert.False(canRefresh);
  }
}
