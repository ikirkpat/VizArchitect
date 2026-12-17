using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanChangeItemViewModelTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly PlanStatusDto IsNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
  private static readonly PlanStatusDto IsRenamed = new PlanStatusDto(new[] { PlanStatus.Renamed }, null);

  [Fact]
  public async Task Revert_OneChange_RevertsWithoutAsking()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    openSystem.PlanChanges = new[] { Orders() };
    PlanChangesViewModel changes = PlanChangesViewModelTests.NewChanges(openSystem, dialogs);
    changes.Reload();

    // When
    await changes.Items[0].RevertCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForComponent(OrdersId) }, write.Arguments);
  }

  [Fact]
  public async Task Revert_ABoxWithThreeChanges_AsksWithTheCount()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    openSystem.PlanChanges = new[] { Orders(BuildUnit("api"), BuildUnit("web")) };
    PlanChangesViewModel changes = PlanChangesViewModelTests.NewChanges(openSystem, dialogs);
    changes.Reload();

    // When
    await changes.Items[0].RevertCommand.ExecuteAsync(null);

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Contains("3 changes", question);
    Assert.Single(openSystem.PlanWrites);
  }

  [Fact]
  public async Task Revert_NotConfirmed_ChangesNothing()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    openSystem.PlanChanges = new[] { Orders(BuildUnit("api"), BuildUnit("web")) };
    PlanChangesViewModel changes = PlanChangesViewModelTests.NewChanges(openSystem, dialogs);
    changes.Reload();

    // When
    await changes.Items[0].RevertCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(openSystem.PlanWrites);
  }

  [Fact]
  public void Problem_IsShown()
  {
    // Given
    PlanStatusDto flagged = new PlanStatusDto(new[] { PlanStatus.New }, "This already exists in the code.");
    PlanChangeDto change = Orders() with { Status = flagged };

    // When
    PlanChangeItemViewModel item = new PlanChangeItemViewModel(LineOf(change), (entry, way) => { }, entry => Task.CompletedTask, () => true, new PlanChangeExpansion());

    // Then
    Assert.True(item.HasProblem);
    Assert.Equal("This already exists in the code.", item.Problem);
  }

  [Fact]
  public void FromLine_ShowsPathAndChildLines()
  {
    // Given
    PlanChangeLine child = new PlanChangeLine(BuildUnit("api"), null, Array.Empty<PlanChangeLine>());
    PlanChangeLine line = new PlanChangeLine(Orders(), "Endpoints/Classrooms/", new[] { child });

    // When
    PlanChangeItemViewModel item = new PlanChangeItemViewModel(line, (entry, way) => { }, entry => Task.CompletedTask, () => true, new PlanChangeExpansion());

    // Then
    Assert.Equal("Endpoints/Classrooms/", item.Path);
    Assert.True(item.HasPath);
    PlanChangeItemViewModel shownChild = Assert.Single(item.Children);
    Assert.Equal("api", shownChild.Name);
    Assert.False(shownChild.HasPath);
  }

  [Fact]
  public void Jump_WithNewTabInFront_OpensInNewTab()
  {
    // Given
    PlanChangeDto change = Orders();
    List<(PlanChangeDto Change, OpenWay Way)> jumped = new List<(PlanChangeDto Change, OpenWay Way)>();
    PlanChangeItemViewModel item = new PlanChangeItemViewModel(LineOf(change), (entry, way) => jumped.Add((entry, way)), entry => Task.CompletedTask, () => true, new PlanChangeExpansion());

    // When
    item.JumpInCommand.Execute(OpenWay.NewTabInFront);

    // Then
    Assert.Equal((change, OpenWay.NewTabInFront), Assert.Single(jumped));
  }

  [Fact]
  public async Task AMembershipChange_RevertsWithItsOwnRef()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    PlanItemRef membership = PlanItemRef.ForPackageMembership("NLog");
    PlanChangeDto nlog = new PlanChangeDto(membership, "NLog", "«external package»", IsNew, null, null, null, Array.Empty<PlanChangeDto>());
    PlanChangeDto logging = new PlanChangeDto(PlanItemRef.ForPackageGroup(ItemId.Parse("logging")), "Logging", "«package group»", IsNew, null, null, null, new[] { nlog });
    openSystem.PlanChanges = new[] { logging };
    PlanChangesViewModel changes = PlanChangesViewModelTests.NewChanges(openSystem, dialogs);
    changes.Reload();

    // When
    await changes.Items[0].Children[0].RevertCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { membership }, write.Arguments);
  }

  private static PlanChangeLine LineOf(PlanChangeDto change)
  {
    return new PlanChangeLine(change, null, Array.Empty<PlanChangeLine>());
  }

  private static PlanChangeDto Orders(params PlanChangeDto[] children)
  {
    return new PlanChangeDto(PlanItemRef.ForComponent(OrdersId), "Orders", "«component»", IsRenamed, "renamed from Sales", null, null, children);
  }

  private static PlanChangeDto BuildUnit(string id)
  {
    PlanItemRef item = PlanItemRef.ForBuildUnit(OrdersId, ItemId.Parse(id));
    return new PlanChangeDto(item, id, "«build unit»", IsNew, null, CodeScopeRef.ForComponent(OrdersId), null, Array.Empty<PlanChangeDto>());
  }

  private static FakeOpenSystem SystemWithPlanOpen()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    return openSystem;
  }
}
