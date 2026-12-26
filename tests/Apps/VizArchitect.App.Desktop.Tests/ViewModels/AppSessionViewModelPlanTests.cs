using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class AppSessionViewModelPlanTests
{
  private const string FolderPath = "/systems/shop";
  private const string SystemFile = FolderPath + "/shop.vas";
  private const string OtherSystemFile = "/systems/billing/billing.vas";
  private const string RefundsFile = "/archive/refunds.vap";
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly PlanDto Payments = new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null);
  private static readonly PlanDto Refunds = Payments with { Id = ItemId.Parse("refunds"), Title = "Refunds" };
  private static readonly PlanFileDto RefundsOfThisSystem = new PlanFileDto(SystemFile, ItemId.Parse("refunds"), "Refunds", true);
  private static readonly PlanFileDto RefundsOfAnotherSystem = new PlanFileDto(OtherSystemFile, ItemId.Parse("refunds"), "Refunds", true);

  [Fact]
  public async Task NewPlan_ShowsThePlanDialog()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    PlanDialogViewModel? shown = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      shown = (PlanDialogViewModel)dialogViewModel;
      shown.IdText = "add-payments";
      shown.PlanTitle = "Add payments";
      return shown.Confirm();
    });

    // When
    await viewModel.NewPlanCommand.ExecuteAsync(null);

    // Then
    Assert.NotNull(shown);
    Assert.Equal(DialogText.NewPlanTitle, shown.Title);
    Assert.Equal(PlanId, openSystem.OpenPlanId);
  }

  [Fact]
  public async Task EditPlan_IsOffWithNoPlanOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.StartWithPlans(Payments);

    // When
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);

    // Then
    Assert.False(viewModel.EditPlanCommand.CanExecute(null));
    Assert.False(viewModel.DeletePlanCommand.CanExecute(null));
    Assert.True(viewModel.NewPlanCommand.CanExecute(null));
  }

  [Fact]
  public async Task DeletePlan_Confirmed_DeletesTheOpenPlanThenSaves()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerConfirm(true);

    // When
    await viewModel.DeletePlanCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { nameof(IOpenSystem.DeletePlan), nameof(IOpenSystem.PendingCodeArtifactsMove), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Empty(openSystem.Plans);
    Assert.Equal(string.Format(DialogText.DeletePlanQuestionFormat, "Add payments"), Assert.Single(dialogs.ConfirmQuestionsAsked));
  }

  [Fact]
  public async Task DeletePlan_Cancelled_ChangesNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerConfirm(false);

    // When
    await viewModel.DeletePlanCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(openSystem.Calls);
    Assert.Single(openSystem.Plans);
  }

  [Fact]
  public async Task DeletePlan_OnASystemNeverSaved_DoesNotSave()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerConfirm(true);

    // When
    await viewModel.DeletePlanCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { nameof(IOpenSystem.DeletePlan) }, openSystem.Calls);
    Assert.Empty(openSystem.Plans);
  }

  [Fact]
  public async Task OpenPlan_PicksThenAsksToSaveThenOpens()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    OpenPlanDialogViewModel? shown = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      shown = (OpenPlanDialogViewModel)dialogViewModel;
      shown.Selected = shown.Plans[0];
      return shown.Confirm();
    });
    dialogs.AnswerUnsaved(UnsavedChoice.Save);

    // When
    await viewModel.OpenPlanCommand.ExecuteAsync(null);

    // Then
    Assert.NotNull(shown);
    Assert.Equal(new[] { nameof(IOpenSystem.PendingCodeArtifactsMove), nameof(IOpenSystem.Save), nameof(IOpenSystem.OpenPlan) }, openSystem.Calls);
    Assert.Equal(PlanId, openSystem.OpenPlanId);
    Assert.True(viewModel.IsPlanOpen);
  }

  [Fact]
  public async Task OpenPlan_Browse_GuardsThenOpensThePlanFile()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);
    openSystem.PutPlanFile("/archive/refunds.vap", Payments with { Id = ItemId.Parse("refunds"), Title = "Refunds" });
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerPlanFileToOpen("/archive/refunds.vap");
    dialogs.AnswerDialog(dialogViewModel =>
    {
      OpenPlanDialogViewModel dialog = (OpenPlanDialogViewModel)dialogViewModel;
      dialog.BrowseCommand.Execute(null);
      return true;
    });
    dialogs.AnswerUnsaved(UnsavedChoice.Save);

    // When
    await viewModel.OpenPlanCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { nameof(IOpenSystem.PendingCodeArtifactsMove), nameof(IOpenSystem.Save), nameof(IOpenSystem.OpenPlanFile) }, openSystem.Calls);
    Assert.Equal(PlanRef.ForFile("/archive/refunds.vap"), openSystem.OpenPlanRef);
  }

  [Fact]
  public async Task OpenPlan_WithNoPlansInTheFolder_IsStillEnabled()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);

    // When
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);

    // Then
    Assert.Empty(openSystem.Plans);
    Assert.True(viewModel.OpenPlanCommand.CanExecute(null));
  }

  [Fact]
  public async Task FileHandedOver_PlanFileNamingTheOpenSystem_GuardsThenOpensIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ScriptedRunningApp runningApp = new ScriptedRunningApp();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);
    openSystem.PutPlanFile(RefundsFile, Refunds);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile(RefundsFile, RefundsOfThisSystem);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs, runningApp, sessions: sessions);
    dialogs.AnswerUnsaved(UnsavedChoice.Save);
    int frontRequests = 0;
    viewModel.BringToFrontRequested += (sender, args) => frontRequests++;

    // When
    runningApp.HandOverFromAnotherLaunch("/archive/refunds.vap");
    await viewModel.HandedOverWork;

    // Then
    Assert.Equal(new[] { nameof(IOpenSystem.PendingCodeArtifactsMove), nameof(IOpenSystem.Save), nameof(IOpenSystem.OpenPlanFile) }, openSystem.Calls);
    Assert.Equal(PlanRef.ForFile("/archive/refunds.vap"), openSystem.OpenPlanRef);
    Assert.Equal(1, frontRequests);
  }

  [Fact]
  public async Task FileHandedOver_PlanFileNamingAnotherSystem_AsksWhichSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ScriptedRunningApp runningApp = new ScriptedRunningApp();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile(RefundsFile, RefundsOfAnotherSystem);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs, runningApp, sessions: sessions);
    PlanSystemDialogViewModel? asked = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      asked = (PlanSystemDialogViewModel)dialogViewModel;
      return false;
    });

    // When
    runningApp.HandOverFromAnotherLaunch(RefundsFile);
    await viewModel.HandedOverWork;

    // Then
    Assert.Equal("Refunds", asked?.PlanTitle);
    Assert.Null(openSystem.OpenPlanRef);
  }

  [Fact]
  public async Task OpenFile_PlanFileNamingTheOpenSystem_OpensItWithoutAsking()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.PutPlanFile(RefundsFile, Refunds);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile(RefundsFile, RefundsOfThisSystem);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs, sessions: sessions);
    dialogs.AnswerSystemOrPlanFileToOpen(RefundsFile);

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Same(openSystem, viewModel.Primary.Map!.OpenSystem);
    Assert.Equal(PlanRef.ForFile(RefundsFile), openSystem.OpenPlanRef);
  }

  [Fact]
  public async Task OpenFile_PlanFileNamingTheOpenSystem_GuardsUnsavedWorkAsSwitchingPlans()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.PutPlanFile(RefundsFile, Refunds);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile(RefundsFile, RefundsOfThisSystem);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs, sessions: sessions);
    dialogs.AnswerSystemOrPlanFileToOpen(RefundsFile);
    dialogs.AnswerUnsaved(UnsavedChoice.Save);

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { nameof(IOpenSystem.PendingCodeArtifactsMove), nameof(IOpenSystem.Save), nameof(IOpenSystem.OpenPlanFile) }, openSystem.Calls);
    Assert.Same(openSystem, viewModel.Primary.Map!.OpenSystem);
  }

  [Fact]
  public async Task OpenFile_PlanFileNamingAnotherSystem_AsksOfferingTheOpenSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile(RefundsFile, RefundsOfAnotherSystem);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs, sessions: sessions);
    dialogs.AnswerSystemOrPlanFileToOpen(RefundsFile);
    PlanSystemDialogViewModel? asked = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      asked = (PlanSystemDialogViewModel)dialogViewModel;
      return false;
    });

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.True(asked?.HasOpenSystem);
    Assert.Equal(openSystem.Current.Name, asked?.OpenSystemName);
  }

  [Fact]
  public async Task OpenFile_PlanFileUseTheOpenSystem_OpensItOverTheOpenSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.PutPlanFile(RefundsFile, Refunds);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile(RefundsFile, RefundsOfAnotherSystem);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs, sessions: sessions);
    dialogs.AnswerSystemOrPlanFileToOpen(RefundsFile);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      PlanSystemDialogViewModel dialog = (PlanSystemDialogViewModel)dialogViewModel;
      dialog.UseOpenSystemCommand.Execute(null);
      return true;
    });

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Same(openSystem, viewModel.Primary.Map!.OpenSystem);
    Assert.Equal(PlanRef.ForFile(RefundsFile), openSystem.OpenPlanRef);
  }

  [Fact]
  public async Task OpenFile_PlanFileAnotherSystemChosen_GuardsLeavesAndOpensBoth()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    FakeOpenSystem billing = new FakeOpenSystem(FakeOpenSystem.NewSystem("billing", "Billing").Current, "/systems/billing", false);
    billing.PutPlanFile(RefundsFile, Refunds);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(OtherSystemFile, billing);
    sessions.PutPlanFile(RefundsFile, RefundsOfAnotherSystem);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs, sessions: sessions);
    dialogs.AnswerSystemOrPlanFileToOpen(RefundsFile);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      PlanSystemDialogViewModel dialog = (PlanSystemDialogViewModel)dialogViewModel;
      dialog.UsePlansSystemCommand.Execute(null);
      return true;
    });
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.True(openSystem.IsClosed);
    Assert.Same(billing, viewModel.Primary.Map!.OpenSystem);
    Assert.Equal(PlanRef.ForFile(RefundsFile), billing.OpenPlanRef);
  }

  [Fact]
  public async Task OpenFile_PlanFileDialogCancelled_KeepsWhatWasOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile(RefundsFile, RefundsOfAnotherSystem);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs, sessions: sessions);
    dialogs.AnswerSystemOrPlanFileToOpen(RefundsFile);
    dialogs.AnswerDialog(dialogViewModel => false);

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Same(openSystem, viewModel.Primary.Map!.OpenSystem);
    Assert.Null(openSystem.OpenPlanRef);
  }

  [Fact]
  public async Task OpenFile_UnreadablePlanFile_ShowsWhyAndKeepsWhatWasOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerSystemOrPlanFileToOpen(RefundsFile);

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { $"There's no plan file {RefundsFile}." }, dialogs.ErrorsShown);
    Assert.Same(openSystem, viewModel.Primary.Map!.OpenSystem);
  }

  [Fact]
  public async Task OpenFile_PlanRefused_ShowsWhyAndKeepsWhatWasOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile(RefundsFile, RefundsOfThisSystem);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs, sessions: sessions);
    dialogs.AnswerSystemOrPlanFileToOpen(RefundsFile);

    // When
    await viewModel.OpenFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { $"There's no plan file {RefundsFile}." }, dialogs.ErrorsShown);
    Assert.Null(openSystem.OpenPlanRef);
  }

  [Fact]
  public async Task FileHandedOver_WithNoSystem_AsksWhichSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ScriptedRunningApp runningApp = new ScriptedRunningApp();
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile("/archive/refunds.vap", new PlanFileDto(FolderPath + "/shop.vas", ItemId.Parse("refunds"), "Refunds", true));
    AppSessionViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), null, null, runningApp);
    PlanSystemDialogViewModel? asked = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      asked = (PlanSystemDialogViewModel)dialogViewModel;
      return false;
    });

    // When
    runningApp.HandOverFromAnotherLaunch("/archive/refunds.vap");
    await viewModel.HandedOverWork;

    // Then
    Assert.Equal("Refunds", asked?.PlanTitle);
    Assert.Null(viewModel.Primary.Map);
  }

  [Fact]
  public async Task FileHandedOver_WhileASystemOpens_WaitsThenOpensIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ScriptedRunningApp runningApp = new ScriptedRunningApp();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.PutPlanFile("/archive/refunds.vap", Payments with { Id = ItemId.Parse("refunds"), Title = "Refunds" });
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(FolderPath + "/shop.vas", openSystem);
    sessions.PutPlanFile(RefundsFile, RefundsOfThisSystem);
    sessions.HoldOpens();
    AppSessionViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), null, null, runningApp);
    dialogs.AnswerSystemOrPlanFileToOpen(FolderPath + "/shop.vas");
    Task opening = viewModel.OpenFileCommand.ExecuteAsync(null);

    // When
    runningApp.HandOverFromAnotherLaunch("/archive/refunds.vap");
    Task handedOverWhileOpening = viewModel.HandedOverWork;
    sessions.ReleaseOpens();
    await opening;
    await viewModel.HandedOverWork;

    // Then
    Assert.True(handedOverWhileOpening.IsCompleted);
    Assert.Equal(new[] { nameof(IOpenSystem.OpenPlanFile) }, openSystem.Calls);
  }

  [Fact]
  public async Task ClosePlan_ClosesThePlanInTheBackground()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs, runner: runner);

    // When
    Task closing = viewModel.ClosePlanCommand.ExecuteAsync(null);
    bool isClosedOnTheUiThread = openSystem.Calls.Contains(nameof(IOpenSystem.ClosePlan));
    runner.FinishWork();
    await closing;

    // Then
    Assert.False(isClosedOnTheUiThread);
    Assert.Null(openSystem.OpenPlanId);
  }

  [Fact]
  public async Task ClosePlan_AsksToSaveThenCloses()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);

    // When
    await viewModel.ClosePlanCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { nameof(IOpenSystem.DiscardUnsavedChanges), nameof(IOpenSystem.ClosePlan) }, openSystem.Calls);
    Assert.Null(openSystem.OpenPlanId);
    Assert.False(viewModel.IsPlanOpen);
  }

  [Fact]
  public async Task NewPlan_WhileAPlanIsOpenWithUnsavedWork_AsksToSaveFirst()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);

    // When
    await viewModel.NewPlanCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.Empty(openSystem.Calls);
    Assert.Equal(PlanId, openSystem.OpenPlanId);
  }

  [Fact]
  public async Task OpenPlan_FromTheActualStateWithUnsavedWork_AsksToSaveFirst()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      OpenPlanDialogViewModel dialog = (OpenPlanDialogViewModel)dialogViewModel;
      dialog.Selected = dialog.Plans[0];
      return dialog.Confirm();
    });
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);

    // When
    await viewModel.OpenPlanCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.Null(openSystem.OpenPlanId);
  }

  [Fact]
  public async Task Title_ShowsTheOpenPlansTitle()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.StartWithPlans(Payments);
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    List<string?> changed = new List<string?>();
    viewModel.PropertyChanged += (sender, args) => changed.Add(args.PropertyName);

    // When
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));

    // Then
    Assert.Contains(nameof(AppSessionViewModel.Title), changed);
    Assert.Contains(nameof(AppSessionViewModel.IsPlanOpen), changed);
    Assert.Contains("Add payments", viewModel.Title);
  }

  [Fact]
  public async Task ReadOnly_TurnsOffPlanWritesButKeepsOpenAndClosePlan()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    openSystem.PlanChanges = new[] { SystemChange() };
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    viewModel.Primary.Map!.PlanChanges.ViewMode = ChangeListViewMode.Structured;

    // When
    openSystem.LockBy(EditLockHolder.CliSession, StartedAt);

    // Then
    Assert.False(viewModel.NewPlanCommand.CanExecute(null));
    Assert.False(viewModel.EditPlanCommand.CanExecute(null));
    Assert.False(viewModel.DeletePlanCommand.CanExecute(null));
    Assert.True(viewModel.OpenPlanCommand.CanExecute(null));
    Assert.True(viewModel.ClosePlanCommand.CanExecute(null));
    SystemMapViewModel map = viewModel.Primary.Map!;
    Assert.False(map.Palette.IsShown);
    Assert.False(map.Details.ApplyCommand.CanExecute(null));
    Assert.False(Assert.Single(map.PlanChanges.Items).RevertCommand.CanExecute(null));
  }

  [Fact]
  public async Task TogglePrimarilyNodes_FlipsIsPrimarilyNodes()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    bool isOnAtFirst = viewModel.Primary.IsPrimarilyNodes;

    // When
    viewModel.Primary.TogglePrimarilyNodesCommand.Execute(null);

    // Then
    Assert.False(isOnAtFirst);
    Assert.True(viewModel.Primary.IsPrimarilyNodes);
  }

  [Fact]
  public async Task ToggleShowRemoved_FlipsIsShowingRemoved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    bool isOnAtFirst = viewModel.Primary.IsShowingRemoved;

    // When
    viewModel.Primary.ToggleShowRemovedCommand.Execute(null);

    // Then
    Assert.True(isOnAtFirst);
    Assert.False(viewModel.Primary.IsShowingRemoved);
  }

  [Fact]
  public async Task ToggleDiffsOnly_FlipsIsDiffsOnly()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    bool isOnAtFirst = viewModel.Primary.IsDiffsOnly;

    // When
    viewModel.Primary.ToggleDiffsOnlyCommand.Execute(null);

    // Then
    Assert.False(isOnAtFirst);
    Assert.True(viewModel.Primary.IsDiffsOnly);
    Assert.True(viewModel.Primary.Map!.IsDiffsOnly);
  }

  [Fact]
  public async Task SavePlanAs_PicksAFileThenSavesThere()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    PlanDto saved = Payments with { FilePath = "/systems/shop/plans/add-payments.vap" };
    openSystem.StartWithPlans(saved);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerPlanFileToSave("/archive/payments.vap");

    // When
    await viewModel.SavePlanAsCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("/archive/payments.vap", openSystem.SavedPlanAs);
    Assert.Equal(new ScriptedDialogService.PlanFilePick("add-payments.vap", "/systems/shop/plans"), Assert.Single(dialogs.PlanFilePicks));
  }

  [Fact]
  public async Task SavePlanAs_ShowsTheLoadingBarUntilItsSaved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerPlanFileToSave("/archive/payments.vap");
    MapActivity activity = viewModel.Primary.Map!.Activity;
    List<bool> barShown = new List<bool>();
    activity.PropertyChanged += (_, args) =>
    {
      if (args.PropertyName == nameof(MapActivity.IsBarShown))
      {
        barShown.Add(activity.IsBarShown);
      }
    };

    // When
    await viewModel.SavePlanAsCommand.ExecuteAsync(null);

    // Then
    Assert.NotEmpty(barShown);
    Assert.True(barShown[0]);
    Assert.False(activity.IsBarShown);
  }

  [Fact]
  public async Task SavePlanAs_BackedOut_SavesNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerPlanFileToSave(null);

    // When
    await viewModel.SavePlanAsCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(openSystem.Calls);
    Assert.True(openSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task SavePlanAs_NeverSavedSystem_AsksForAFolderFirst()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerFolderToSave("/systems/new");
    dialogs.AnswerPlanFileToSave("/archive/payments.vap");

    // When
    await viewModel.SavePlanAsCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("/systems/new", openSystem.SavedTo);
    Assert.Equal("/archive/payments.vap", openSystem.SavedPlanAs);
  }

  [Fact]
  public async Task SavePlanAs_OnlyWithAPlanOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);

    // When
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);

    // Then
    Assert.False(viewModel.SavePlanAsCommand.CanExecute(null));
  }

  [Fact]
  public async Task SavePlanAs_Refused_ShowsTheMessageAndKeepsUnsavedWork()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    AppSessionViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerPlanFileToSave("/systems/shop/plans/other.vap");
    openSystem.FailSaveWith(new DomainRuleException("There's already a plan with the ID \"add-payments\" in the plans folder."));

    // When
    await viewModel.SavePlanAsCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("There's already a plan with the ID \"add-payments\" in the plans folder.", Assert.Single(dialogs.ErrorsShown));
    Assert.True(openSystem.HasUnsavedChanges);
  }

  private static PlanChangeDto SystemChange()
  {
    PlanStatusDto isModified = new PlanStatusDto(new[] { PlanStatus.Modified }, null);
    return new PlanChangeDto(
      PlanItemRef.ForSystem(ItemId.Parse("shop")),
      "Shop",
      "«system»",
      isModified,
      null,
      null,
      null,
      Array.Empty<PlanChangeDto>());
  }

  internal static async Task<AppSessionViewModel> OpenedOn(FakeOpenSystem openSystem, ScriptedDialogService dialogs, ScriptedRunningApp? runningApp = null, HeldBackgroundRunner? runner = null, FakeSystemSessions? sessions = null)
  {
    sessions ??= new FakeSystemSessions();
    string systemFile = FolderPath + "/shop.vas";
    sessions.PutSystem(systemFile, openSystem);
    IBackgroundRunner backgroundRunner = runner ?? (IBackgroundRunner)new InlineBackgroundRunner();
    AppSessionViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), backgroundRunner, null, null, runningApp);
    dialogs.AnswerSystemOrPlanFileToOpen(systemFile);
    Task opening = viewModel.OpenFileCommand.ExecuteAsync(null);
    while (runner is not null && !opening.IsCompleted)
    {
      runner.FinishWork();
      runner.EndDelays();
      await Task.Yield();
    }

    await opening;
    return viewModel;
  }
}
