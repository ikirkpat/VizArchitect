using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MainWindowViewModelPlanTests
{
  private const string FolderPath = "/systems/shop";
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly PlanDto Payments = new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt);

  [Fact]
  public async Task NewPlan_ShowsThePlanDialog()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);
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
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);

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
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);
    dialogs.AnswerConfirm(true);

    // When
    await viewModel.DeletePlanCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { nameof(IOpenSystem.DeletePlan), nameof(IOpenSystem.Save) }, openSystem.Calls);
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
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);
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
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);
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
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);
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
    Assert.Equal(new[] { nameof(IOpenSystem.Save), nameof(IOpenSystem.OpenPlan) }, openSystem.Calls);
    Assert.Equal(PlanId, openSystem.OpenPlanId);
    Assert.True(viewModel.IsPlanOpen);
  }

  [Fact]
  public async Task ClosePlan_AsksToSaveThenCloses()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, true);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);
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
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);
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
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);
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
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);
    List<string?> changed = new List<string?>();
    viewModel.PropertyChanged += (sender, args) => changed.Add(args.PropertyName);

    // When
    openSystem.OpenPlan(PlanId);

    // Then
    Assert.Contains(nameof(MainWindowViewModel.Title), changed);
    Assert.Contains(nameof(MainWindowViewModel.IsPlanOpen), changed);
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
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);

    // When
    openSystem.LockBy(EditLockHolder.CliSession, StartedAt);

    // Then
    Assert.False(viewModel.NewPlanCommand.CanExecute(null));
    Assert.False(viewModel.EditPlanCommand.CanExecute(null));
    Assert.False(viewModel.DeletePlanCommand.CanExecute(null));
    Assert.True(viewModel.OpenPlanCommand.CanExecute(null));
    Assert.True(viewModel.ClosePlanCommand.CanExecute(null));
    SystemMapViewModel map = viewModel.Map!;
    Assert.False(map.Palette.IsShown);
    Assert.False(map.Details.ApplyCommand.CanExecute(null));
    Assert.False(Assert.Single(map.PlanChanges.Items).RevertCommand.CanExecute(null));
  }

  [Fact]
  public async Task ToggleDiffsOnly_FlipsIsDiffsOnly()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    openSystem.StartWithPlans(Payments);
    openSystem.OpenPlanId = PlanId;
    MainWindowViewModel viewModel = await OpenedOn(openSystem, dialogs);
    bool isOnAtFirst = viewModel.IsDiffsOnly;

    // When
    viewModel.ToggleDiffsOnlyCommand.Execute(null);

    // Then
    Assert.False(isOnAtFirst);
    Assert.True(viewModel.IsDiffsOnly);
    Assert.True(viewModel.Map!.IsDiffsOnly);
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

  internal static async Task<MainWindowViewModel> OpenedOn(FakeOpenSystem openSystem, ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    string systemFile = FolderPath + "/shop.vas";
    sessions.PutSystem(systemFile, openSystem);
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    dialogs.AnswerSystemFileToOpen(systemFile);
    await viewModel.OpenSystemCommand.ExecuteAsync(null);
    return viewModel;
  }
}
