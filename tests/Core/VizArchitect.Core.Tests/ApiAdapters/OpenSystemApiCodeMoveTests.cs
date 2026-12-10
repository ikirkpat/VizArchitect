using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.Systems.CodeMoveSystems;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class OpenSystemApiCodeMoveTests
{
  private static readonly ItemId PlanId = ItemId.Parse("move-code");
  private static readonly CodeOwnerRef WebRef = CodeOwnerRef.ForBuildUnit(OrdersId, WebId);
  private static readonly CodeOwnerRef DomainRef = CodeOwnerRef.ForBuildUnit(OrdersId, DomainId);
  private static readonly CodeOwnerRef PayRef = CodeOwnerRef.ForBuildUnit(BillingId, PayId);
  private static readonly CodeBoxRef HelperBox = CodeBoxRef.ForNode(WebRef, Helper);
  private static readonly CodeBoxRef OrderBox = CodeBoxRef.ForNode(DomainRef, Order);

  [Fact]
  public void CodeMoveTargetsFor_WithNoPlanOpen_Throws()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => api.CodeMoveTargetsFor(HelperBox));

    // Then
    Assert.Equal(OpenSystemApi.OpenAPlanFirstReason, exception.Message);
  }

  [Fact]
  public void CodeMoveTargetsFor_GivesTheVerdictForEveryTarget()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    CodeMoveTargetsDto targets = api.CodeMoveTargetsFor(HelperBox);

    // Then
    Assert.Equal(17, targets.RefusedReasons.Count);
    Assert.Null(targets.RefusedReasons[CodeBoxRef.ForOwner(DomainRef)]);
    Assert.Null(targets.RefusedReasons[CodeBoxRef.ForNode(PayRef, PayNamespace)]);
    string sameName = string.Format(SoftwareSystem.SameNameTakenReasonFormat, "type", "Helper");
    Assert.Equal(sameName, targets.RefusedReasons[CodeBoxRef.ForNode(DomainRef, DomainNamespace)]);
  }

  [Fact]
  public void CodeMoveCheckFor_ARefusedMove_GivesTheReason()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    CodeMoveCheckDto check = api.CodeMoveCheckFor(OrderBox, CodeBoxRef.ForNode(PayRef, PayNamespace));

    // Then
    Assert.Equal("This would make a loop: Web → Pay → Web.", check.RefusedReason);
    Assert.Empty(check.LinksAdded);
  }

  [Fact]
  public void CodeMoveCheckFor_AnAllowedMove_GivesTheOldOwnersNameAndTheLinksItAddsAndLeavesUnused()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    CodeMoveCheckDto check = api.CodeMoveCheckFor(HelperBox, CodeBoxRef.ForOwner(DomainRef));

    // Then
    Assert.Null(check.RefusedReason);
    Assert.Equal("Web", check.FromOwnerName);
    CodeMoveLinkDto added = Assert.Single(check.LinksAdded);
    Assert.Equal(("Pay", "Domain", true), (added.SourceName, added.TargetName, added.Link.IsFromCode));
    CodeMoveLinkDto unused = Assert.Single(check.LinksLeftUnused);
    Assert.Equal(("Pay", "Web"), (unused.SourceName, unused.TargetName));
  }

  [Fact]
  public void CodeMoveCheckFor_ChangesNothing()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    api.CodeMoveCheckFor(HelperBox, CodeBoxRef.ForOwner(DomainRef));

    // Then
    SoftwareSystem shown = openSystem.PlannedView!.Shown;
    Assert.NotNull(shown.CodeNodeOf(WebOwner, Helper));
    Assert.Null(shown.CodeNodeOf(DomainOwner, Helper));
    Assert.Empty(api.PlanChanges);
  }

  [Fact]
  public void MoveCodeNode_ToANodeInAnotherBuildUnit_ShowsItThereInCodeMapFor()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    CodeBoxRef payNamespace = CodeBoxRef.ForNode(PayRef, PayNamespace);

    // When
    api.MoveCodeNode(HelperBox, payNamespace);

    // Then
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(payNamespace), Array.Empty<CodeBoxRef>(), false);
    CodeMapDto map = api.CodeMapFor(request);
    Assert.Contains(map.Boxes, box => box.Ref == CodeBoxRef.ForNode(PayRef, Helper));
  }

  [Fact]
  public void MoveCodeNode_ToAnOwnersTop_PutsItAtTheTop()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef));

    // Then
    CodeNode moved = openSystem.PlannedView!.Shown.CodeNodeOf(DomainOwner, Helper)!;
    Assert.Null(moved.NamespaceParent);
    Assert.Null(openSystem.PlannedView.Shown.CodeNodeOf(WebOwner, Helper));
  }

  [Fact]
  public void MoveCodeNode_ARefusedMove_ThrowsAndLeavesThePlanUnchanged()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => api.MoveCodeNode(OrderBox, CodeBoxRef.ForNode(PayRef, PayNamespace)));

    // Then
    Assert.Equal("This would make a loop: Web → Pay → Web.", exception.Message);
    Assert.Empty(api.PlanChanges);
  }

  [Fact]
  public void MoveCodeNode_TheChangeSummary_SaysMovedAndNamesTheTarget()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);

    // When
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForNode(PayRef, PayNamespace));

    // Then
    ChangeSummaryDto summary = Assert.Single(summaries)!;
    Assert.Equal((ChangeAction.Moved, ItemKind.Type, "Pay"), (summary.Action, summary.ItemKind, summary.TargetName));
    Assert.Equal(new[] { "Helper" }, summary.ItemNames);
  }

  [Fact]
  public void EditCodeNode_AfterAMoveToAnotherBuildUnit_KeepsTheMove()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef));

    // When
    api.EditCodeNode(CodeBoxRef.ForNode(DomainRef, Helper), "«class»", "Helper", "Helps", new Dictionary<string, string>());

    // Then
    CodeNode moved = openSystem.PlannedView!.Shown.CodeNodeOf(DomainOwner, Helper)!;
    Assert.Equal("Helps", moved.Description);
  }

  private static OpenSystem OpenSystemOn(SoftwareSystem system)
  {
    return new OpenSystem(system, null, CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), Editor.Desktop());
  }

  private static OpenSystemApi NewApi(OpenSystem openSystem)
  {
    IReadOnlyList<ICodeAdapter> adapters = new ICodeAdapter[] { new FakeCodeAdapter() };
    Core.Planning.PlanningHelpFinder help = new Core.Planning.PlanningHelpFinder(new ICodePlanningHelp[] { new FakeCodePlanningHelp() });
    return new OpenSystemApi(openSystem, adapters, new FakeDiskProbe(), help);
  }
}
