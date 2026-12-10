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
  public void MoveCodeNode_IntoANamespaceAddedInThePlan_PutsItThere()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    api.AddCodeNode(WebRef, null, CodeNodeKind.Namespace, "«namespace»", "Sales", null, new Dictionary<string, string>());
    CodeNode sales = openSystem.PlannedView!.Shown.CodeNodesOf(WebOwner).Single(node => node.Name == "Sales");

    // When
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForNode(WebRef, sales.Key));

    // Then
    CodeNode moved = openSystem.PlannedView!.Shown.CodeNodeOf(WebOwner, Helper)!;
    Assert.Equal(sales.Key, moved.NamespaceParent);
  }

  [Fact]
  public void MoveCodeNode_IntoANamespaceAddedInThePlanInAnotherBuildUnit_PutsItThere()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    api.AddCodeNode(PayRef, null, CodeNodeKind.Namespace, "«namespace»", "Sales", null, new Dictionary<string, string>());
    CodeNode sales = openSystem.PlannedView!.Shown.CodeNodesOf(PayOwner).Single(node => node.Name == "Sales");

    // When
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForNode(PayRef, sales.Key));

    // Then
    CodeNode moved = openSystem.PlannedView!.Shown.CodeNodeOf(PayOwner, Helper)!;
    Assert.Equal(sales.Key, moved.NamespaceParent);
  }

  [Fact]
  public void MoveCodeNode_IntoAnotherClass_ShowsItInsideThatClassInCodeMapFor()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    CodeBoxRef page = CodeBoxRef.ForNode(WebRef, Page);

    // When
    api.MoveCodeNode(HelperBox, page);

    // Then
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(page), Array.Empty<CodeBoxRef>(), false);
    CodeMapDto map = api.CodeMapFor(request);
    Assert.Contains(FlattenBoxes(map.Boxes), box => box.Ref == HelperBox);
  }

  [Fact]
  public void MoveCodeNode_IntoAnotherClass_ShowsItInsideThatClassFromTheNamespace()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    CodeBoxRef page = CodeBoxRef.ForNode(WebRef, Page);

    // When
    api.MoveCodeNode(HelperBox, page);

    // Then
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForNode(WebRef, WebNamespace)), new[] { page }, false);
    CodeMapDto map = api.CodeMapFor(request);
    CodeBoxDto pageBox = Assert.Single(map.Boxes, box => box.Ref == page);
    Assert.Contains(FlattenBoxes(pageBox.Children), box => box.Ref == HelperBox);
    Assert.DoesNotContain(map.Boxes, box => box.Ref == HelperBox);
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

  [Fact]
  public void MoveCodeNode_ThatMakesABuildUnitUseAnother_AddsAPackageReference()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef));

    // Then
    Integration needed = SavedReference(PayUnit, DomainUnit);
    Integration added = Assert.Single(openSystem.PlannedView!.Shown.AllLinks(), link => link.IsSameLinkAs(needed));
    Assert.True(added.IsFromCode);
  }

  [Fact]
  public void MoveCodeNode_WithRemovesUnusedLinks_RemovesTheSavedLinkItLeavesUnused()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef), true);

    // Then
    Core.Planning.PlanItemRef unused = Core.Planning.PlanItemRef.ForLink(SavedReference(PayUnit, WebUnit));
    Assert.True(openSystem.PlannedView!.Shown.IsRemoved(unused));
  }

  [Fact]
  public void MoveCodeNode_WithoutRemovesUnusedLinks_KeepsIt()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef));

    // Then
    Core.Planning.PlanItemRef unused = Core.Planning.PlanItemRef.ForLink(SavedReference(PayUnit, WebUnit));
    Assert.False(openSystem.PlannedView!.Shown.IsRemoved(unused));
  }

  [Fact]
  public void MoveCodeNode_IntoAPackage_AddsNoLink()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    api.MoveCodeNode(CodeBoxRef.ForNode(WebRef, Page), CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json@1.0.0")), true);

    // Then
    IReadOnlyList<Core.Planning.Entries.PlanEntry> entries = openSystem.System.PlanAt(Core.Planning.PlanPlace.InPlansFolderFor(PlanId)).Entries;
    Assert.DoesNotContain(entries, entry => entry.Item.IsLink && entry.Change == Core.Planning.PlanEntryChange.Added);
  }

  [Fact]
  public void MoveCodeNode_AfterCodeMoveCheckForOnTheSameSnapshot_GivesTheSameChangeAsWithoutIt()
  {
    // Given
    OpenSystem checkedFirst = OpenSystemOn(Shop());
    OpenSystem notChecked = OpenSystemOn(Shop());
    OpenSystemApi checkedApi = NewApi(checkedFirst);
    OpenSystemApi notCheckedApi = NewApi(notChecked);
    checkedApi.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    notCheckedApi.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    checkedApi.CodeMoveCheckFor(HelperBox, CodeBoxRef.ForOwner(DomainRef));

    // When
    checkedApi.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef), true);
    notCheckedApi.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef), true);

    // Then
    Assert.Equal(EntriesOf(notChecked), EntriesOf(checkedFirst));
  }

  [Fact]
  public void MoveCodeNode_WhenTheSystemChangedSinceTheCheck_RefusesAMoveThatNowMakesALoop()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    CodeBoxRef pageBox = CodeBoxRef.ForNode(WebRef, Page);
    CodeMoveCheckDto check = api.CodeMoveCheckFor(pageBox, CodeBoxRef.ForOwner(PayRef));
    Integration placeCallsSend = CodeMaps.CodeMapBuilderTests.Calls(DomainOwner, Place.Value, PayOwner, Send.Value, ItemKind.Member);
    api.AddIntegration(SystemMapper.ToRef(placeCallsSend));

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => api.MoveCodeNode(pageBox, CodeBoxRef.ForOwner(PayRef)));

    // Then
    Assert.Null(check.RefusedReason);
    Assert.Equal("This would make a loop: Pay → Domain → Pay.", exception.Message);
  }

  [Fact]
  public void MoveCodeNode_WhenALinkEditWouldBeFlagged_KeepsNothing()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    CodeMoveCheckDto check = api.CodeMoveCheckFor(HelperBox, CodeBoxRef.ForOwner(DomainRef));
    openSystem.System.AddIntegration(SavedReference(PayUnit, DomainUnit) with { IsFromCode = true });

    // When
    Assert.Throws<DomainRuleException>(() => api.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef)));

    // Then
    Assert.Single(check.LinksAdded);
    Assert.Empty(EntriesOf(openSystem));
  }

  [Fact]
  public void PlanChanges_AMoveToAnotherOwner_SaysMovedFromTheOldOwner()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForNode(PayRef, PayNamespace));

    // Then
    PlanItemRef helper = PlanItemRef.ForBox(ItemKind.Type, CodeBoxRef.ForNode(PayRef, Helper));
    PlanChangeDto change = Flatten(api.PlanChanges).Single(candidate => candidate.Item == helper);
    Assert.Equal("moved from Web in Web", change.What);
  }

  [Fact]
  public void PlanChanges_ALinkChangeThatCameWithAMove_HasFollows()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());

    // When
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef));

    // Then
    PlanChangeDto added = Flatten(api.PlanChanges).Single(candidate => candidate.Follows is not null);
    Assert.Equal(PlanItemRef.ForBox(ItemKind.Type, CodeBoxRef.ForNode(DomainRef, Helper)), added.Follows);
    Assert.Equal(new[] { PlanStatus.New }, added.Status.Statuses);
  }

  [Fact]
  public void CodeMapFor_TheMovedBoxIsMoved_AndItsFollowedLineRolledUpFromAnotherBuildUnitIsModified()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Shop()));
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    CodeBoxRef domainHelper = CodeBoxRef.ForNode(DomainRef, Helper);
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef));

    // When
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(DomainRef)), new[] { domainHelper }, false);
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    CodeBoxDto box = FlattenBoxes(map.Boxes).Single(candidate => candidate.Ref == domainHelper);
    Assert.Contains(PlanStatus.Moved, box.PlanStatus!.Value.Statuses);
    CodeLineDto line = Assert.Single(map.Lines, candidate => candidate.To == CodeBoxRef.ForNode(DomainRef, Format));
    Assert.Equal(new[] { PlanStatus.Modified }, line.PlanStatus!.Value.Statuses);
  }

  [Fact]
  public void MoveCodeNode_BackToItsActualPlace_LeavesNoChange()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Move code", null, Array.Empty<string>());
    api.MoveCodeNode(HelperBox, CodeBoxRef.ForOwner(DomainRef), true);

    // When
    api.MoveCodeNode(CodeBoxRef.ForNode(DomainRef, Helper), CodeBoxRef.ForNode(WebRef, WebNamespace));

    // Then
    Assert.Empty(EntriesOf(openSystem));
    Assert.Empty(api.PlanChanges);
  }

  private static IEnumerable<PlanChangeDto> Flatten(IEnumerable<PlanChangeDto> changes)
  {
    return changes.SelectMany(change => Flatten(change.Children).Prepend(change));
  }

  private static IEnumerable<CodeBoxDto> FlattenBoxes(IEnumerable<CodeBoxDto> boxes)
  {
    return boxes.SelectMany(box => FlattenBoxes(box.Children).Prepend(box));
  }

  private static IReadOnlyList<(Core.Planning.PlanItemRef, Core.Planning.PlanEntryChange, string)> EntriesOf(OpenSystem openSystem)
  {
    IReadOnlyList<Core.Planning.Entries.PlanEntry> entries = openSystem.System.PlanAt(Core.Planning.PlanPlace.InPlansFolderFor(PlanId)).Entries;
    return entries
      .Select(entry => (entry.Item, entry.Change, string.Join(";", entry.Fields.OrderBy(field => field.Key).Select(field => $"{field.Key}={field.Value}"))))
      .ToList();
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
