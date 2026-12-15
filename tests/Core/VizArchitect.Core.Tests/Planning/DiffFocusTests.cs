using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Flows;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.Planning.OverlayMergeTests;

namespace VizArchitect.Core.Tests.Planning;

public class DiffFocusTests
{
  private static readonly PlanStatusSet Modified = new PlanStatusSet(new[] { PlanStatus.Modified }, null);
  private static readonly PlanStatusSet Removed = new PlanStatusSet(new[] { PlanStatus.Removed }, null);
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId BankId = ItemId.Parse("bank");
  private static readonly ItemId MailId = ItemId.Parse("mail");
  private static readonly CodeOwner Owner = CodeOwner.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));

  [Fact]
  public void ForCodeMap_UnchangedBoxWithNoLineToADiff_IsOutside()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox unchanged = Box("Unchanged", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, unchanged }, Array.Empty<CodeMapLine>());

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.True(focus.IsOutside(unchanged.Key));
    Assert.False(focus.IsOutside(changed.Key));
  }

  [Fact]
  public void ForCodeMap_FlaggedBox_StaysInside()
  {
    // Given
    PlanStatusSet flagged = PlanStatusSet.Unchanged.WithProblem("This already exists in the code.");
    CodeMapBox box = Box("Flagged", flagged);
    CodeMap map = Map(new[] { box }, Array.Empty<CodeMapLine>());

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutside(box.Key));
  }

  [Fact]
  public void ForCodeMap_BoxAChangedLineFromADiffEndsAt_StaysInside()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox target = Box("Target", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, target }, new[] { ChangedLine(changed, target) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutside(target.Key));
  }

  [Fact]
  public void ForCodeMap_BoxAChangedLineToADiffStartsAt_StaysInside()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox source = Box("Source", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, source }, new[] { ChangedLine(source, changed) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutside(source.Key));
  }

  [Fact]
  public void ForCodeMap_BoxAnUnchangedLineJoinsToADiff_IsOutside()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox user = Box("User", PlanStatusSet.Unchanged);
    CodeMapBox used = Box("Used", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, user, used }, new[] { Line(user, changed), Line(changed, used) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.True(focus.IsOutside(user.Key));
    Assert.True(focus.IsOutside(used.Key));
  }

  [Fact]
  public void ForCodeMap_BoxJoinedByARolledUpLineHoldingAChange_StaysInside()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox closed = Box("Closed", PlanStatusSet.Unchanged);
    CodeMapLine rolledUp = ChangedLine(changed, closed) with { IsRollUp = true };
    CodeMap map = Map(new[] { changed, closed }, new[] { rolledUp });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutside(closed.Key));
  }

  [Fact]
  public void ForCodeMap_BoxAnUnchangedRolledUpLineJoinsToABoxHoldingAChange_IsOutside()
  {
    // Given
    CodeMapBox holdingAChange = Box("ApiCore", Modified);
    CodeMapBox used = Box("Admin", PlanStatusSet.Unchanged);
    CodeMapLine rolledUp = Line(holdingAChange, used) with { IsRollUp = true };
    CodeMap map = Map(new[] { holdingAChange, used }, new[] { rolledUp });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.True(focus.IsOutside(used.Key));
  }

  [Fact]
  public void ForCodeMap_NeighbourOfANeighbour_IsOutside()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox neighbour = Box("Neighbour", PlanStatusSet.Unchanged);
    CodeMapBox farther = Box("Farther", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, neighbour, farther }, new[] { ChangedLine(changed, neighbour), ChangedLine(neighbour, farther) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.True(focus.IsOutside(farther.Key));
  }

  [Fact]
  public void ForCodeMap_ExpandedBoxHoldingAKeptChild_StaysInside()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox neighbour = Box("Neighbour", PlanStatusSet.Unchanged);
    CodeMapBox holder = Box("Holder", PlanStatusSet.Unchanged, neighbour);
    CodeMap map = Map(new[] { changed, holder }, new[] { ChangedLine(changed, neighbour) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutside(holder.Key));
  }

  [Fact]
  public void ForCodeMap_TargetOfAPlannedLink_StaysInsideButItsOtherNeighboursDont()
  {
    // Given
    PlanStatusSet newLink = new PlanStatusSet(new[] { PlanStatus.New }, null);
    CodeMapBox source = Box("Source", Modified);
    CodeMapBox target = Box("Target", PlanStatusSet.Unchanged);
    CodeMapBox otherUser = Box("OtherUser", PlanStatusSet.Unchanged);
    CodeMapLine plannedLink = Line(source, target) with { PlanStatus = newLink };
    CodeMap map = Map(new[] { source, target, otherUser }, new[] { plannedLink, Line(otherUser, target) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutside(target.Key));
    Assert.True(focus.IsOutside(otherUser.Key));
  }

  [Fact]
  public void ForCodeMap_UnchangedTargetOfAChangedLine_IsOutsidePrimary()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox target = Box("Target", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, target }, new[] { ChangedLine(changed, target) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutside(target.Key));
    Assert.True(focus.IsOutsidePrimary(target.Key));
    Assert.False(focus.IsOutsidePrimary(changed.Key));
  }

  [Fact]
  public void ForCodeMap_UnchangedSourceOfAChangedLineIntoADiff_StaysInsidePrimary()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox source = Box("Source", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, source }, new[] { ChangedLine(source, changed) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutsidePrimary(source.Key));
  }

  [Fact]
  public void ForCodeMap_ExpandedBoxHoldingOnlyAnUnchangedTarget_IsOutsidePrimary()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox target = Box("Target", PlanStatusSet.Unchanged);
    CodeMapBox holder = Box("Holder", PlanStatusSet.Unchanged, target);
    CodeMap map = Map(new[] { changed, holder }, new[] { ChangedLine(changed, target) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutside(holder.Key));
    Assert.True(focus.IsOutsidePrimary(holder.Key));
  }

  [Fact]
  public void ForCodeMap_UnchangedBoxJoinedToADiffOnlyByAWhollyRemovedLine_IsOutsideLessRemoved()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox target = Box("Target", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, target }, new[] { WhollyRemovedLine(changed, target) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutside(target.Key));
    Assert.True(focus.IsOutsideLessRemoved(target.Key));
    Assert.False(focus.IsOutsideLessRemoved(changed.Key));
  }

  [Fact]
  public void ForCodeMap_RemovedSourceOfAChangedLineIntoADiff_IsOutsideLessRemoved()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox removed = Box("Removed", Removed);
    CodeMap map = Map(new[] { changed, removed }, new[] { ChangedLine(removed, changed) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutside(removed.Key));
    Assert.True(focus.IsOutsideLessRemoved(removed.Key));
  }

  [Fact]
  public void ForCodeMap_BoxChangedOnlyByHoldingARemovedItem_StaysInsideLessRemoved()
  {
    // Given
    CodeMapBox removed = Box("Removed", Removed);
    CodeMapBox holder = Box("Holder", Modified, removed);
    CodeMap map = Map(new[] { holder }, Array.Empty<CodeMapLine>());

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.True(focus.IsOutsideLessRemoved(removed.Key));
    Assert.False(focus.IsOutsideLessRemoved(holder.Key));
  }

  [Fact]
  public void ForCodeMap_LineWithARemovedAndAnAddedLink_StillKeepsItsUnchangedNeighborLessRemoved()
  {
    // Given
    PlanStatusSet removedAndNew = new PlanStatusSet(new[] { PlanStatus.Removed, PlanStatus.New }, null);
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox target = Box("Target", PlanStatusSet.Unchanged);
    CodeMapLine line = Line(changed, target, isRollUp: true) with { PlanStatus = removedAndNew };
    CodeMap map = Map(new[] { changed, target }, new[] { line });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutsideLessRemoved(target.Key));
  }

  [Fact]
  public void ForCodeMap_UnchangedSourceJoinedIntoADiffOnlyByARemovedLine_IsOutsidePrimaryLessRemoved()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox source = Box("Source", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, source }, new[] { WhollyRemovedLine(source, changed) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.False(focus.IsOutsidePrimary(source.Key));
    Assert.True(focus.IsOutsidePrimaryLessRemoved(source.Key));
  }

  [Fact]
  public void MarksOf_GivesEveryAnswerForTheBox()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox target = Box("Target", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, target }, new[] { ChangedLine(changed, target) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    DiffMarksDto expected = new DiffMarksDto(false, true, false, true);
    Assert.Equal(expected, focus.MarksOf(target.Key));
  }

  [Fact]
  public void ForCodeMap_KeptBoxJoinedToAnOutsideBox_HasLeftOutNeighbours()
  {
    // Given
    CodeMapBox changed = Box("Changed", Modified);
    CodeMapBox neighbour = Box("Neighbour", PlanStatusSet.Unchanged);
    CodeMapBox farther = Box("Farther", PlanStatusSet.Unchanged);
    CodeMap map = Map(new[] { changed, neighbour, farther }, new[] { ChangedLine(changed, neighbour), Line(farther, neighbour) });

    // When
    DiffFocusResult<CodeBoxKey> focus = DiffFocus.ForCodeMap(map);

    // Then
    Assert.True(focus.HasLeftOutNeighbors(neighbour.Key));
    Assert.False(focus.HasLeftOutNeighbors(changed.Key));
  }

  [Fact]
  public void ForFlow_ChangedStep_KeepsItsAncestorsButNotItsUnchangedChildren()
  {
    // Given
    FlowTreeNode child = Step("0.0.0");
    FlowTreeNode changed = Step("0.0", child);
    FlowTreeNode parent = Step("0", changed);
    FlowTreeNode root = Step("root", parent);
    MethodFlowTree tree = new MethodFlowTree(root, Array.Empty<FlowClassBox>());

    // When
    DiffFocusResult<string> focus = DiffFocus.ForFlow(tree, node => StatusWhenPathIs(node, "0.0"));

    // Then
    Assert.Equal(new[] { "0.0.0" }, focus.Outside.Order());
  }

  [Fact]
  public void ForFlow_UnchangedSubtreeAwayFromChanges_IsOutside()
  {
    // Given
    FlowTreeNode changed = Step("0");
    FlowTreeNode farLeaf = Step("1.0");
    FlowTreeNode farStep = Step("1", farLeaf);
    FlowTreeNode root = Step("root", changed, farStep);
    MethodFlowTree tree = new MethodFlowTree(root, Array.Empty<FlowClassBox>());

    // When
    DiffFocusResult<string> focus = DiffFocus.ForFlow(tree, node => StatusWhenPathIs(node, "0"));

    // Then
    Assert.Equal(new[] { "1", "1.0" }, focus.Outside.Order());
  }

  [Fact]
  public void ForFlow_ArrowBackToAChangedNode_LeavesTheArrowNodeOut()
  {
    // Given
    FlowTreeNode arrow = Step("1.0.0") with { LoopsBackTo = "0" };
    FlowTreeNode middle = Step("1.0", arrow);
    FlowTreeNode other = Step("1", middle);
    FlowTreeNode changed = Step("0");
    FlowTreeNode root = Step("root", changed, other);
    MethodFlowTree tree = new MethodFlowTree(root, Array.Empty<FlowClassBox>());

    // When
    DiffFocusResult<string> focus = DiffFocus.ForFlow(tree, node => StatusWhenPathIs(node, "0"));

    // Then
    Assert.True(focus.IsOutside(arrow.Path));
  }

  [Fact]
  public void ForFlow_RemovedStep_IsOutsideLessRemovedAndPrimaryAnswersMatchThePlainOnes()
  {
    // Given
    FlowTreeNode removed = Step("0");
    FlowTreeNode kept = Step("1");
    FlowTreeNode root = Step("root", removed, kept);
    MethodFlowTree tree = new MethodFlowTree(root, Array.Empty<FlowClassBox>());

    // When
    DiffFocusResult<string> focus = DiffFocus.ForFlow(tree, node => RemovedWhenPathIs(node, "0"));

    // Then
    Assert.False(focus.IsOutside(removed.Path));
    Assert.True(focus.IsOutsideLessRemoved(removed.Path));
    Assert.Equal(focus.Outside.Order(), focus.OutsidePrimary.Order());
    Assert.Equal(focus.OutsideLessRemoved.Order(), focus.OutsidePrimaryLessRemoved.Order());
  }

  [Fact]
  public void ForWorld_ExternalSystemAnUnchangedLinkJoinsToAChangedSystem_IsOutside()
  {
    // Given
    SoftwareSystem system = ShopWithBankAndMail();
    system.AddIntegration(CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(BankId)));
    PlanEntry describeShop = PlanEntry.For(Core.Planning.PlanItemRef.ForSystem(ShopId), PlanEntryChange.Changed, Fields((PlanFields.Description, "Sells things")));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(describeShop));

    // When
    DiffFocusResult<ItemId> focus = DiffFocus.ForWorld(planned.Shown, planned);

    // Then
    Assert.True(focus.IsOutside(BankId));
  }

  [Fact]
  public void ForWorld_ExternalSystemAPlannedLinkJoinsToTheSystem_StaysInside()
  {
    // Given
    Integration callsBank = CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(BankId));
    PlanEntry addLink = PlanEntry.For(Core.Planning.PlanItemRef.ForLink(callsBank), PlanEntryChange.Added, Fields());
    PlannedSystem planned = OverlayMerge.Build(ShopWithBankAndMail(), PlanWith(addLink));

    // When
    DiffFocusResult<ItemId> focus = DiffFocus.ForWorld(planned.Shown, planned);

    // Then
    Assert.False(focus.IsOutside(BankId));
    Assert.True(focus.IsOutside(MailId));
  }

  [Fact]
  public void ForWorld_ExternalSystemAPlannedLinkFromTheSystemEndsAt_IsOutsidePrimary()
  {
    // Given
    Integration callsBank = CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(BankId));
    PlanEntry addLink = PlanEntry.For(Core.Planning.PlanItemRef.ForLink(callsBank), PlanEntryChange.Added, Fields());
    PlannedSystem planned = OverlayMerge.Build(ShopWithBankAndMail(), PlanWith(addLink));

    // When
    DiffFocusResult<ItemId> focus = DiffFocus.ForWorld(planned.Shown, planned);

    // Then
    Assert.True(focus.IsOutsidePrimary(BankId));
    Assert.False(focus.IsOutsidePrimary(ShopId));
  }

  [Fact]
  public void ForWorld_ExternalSystemJoinedOnlyByARemovedLink_IsOutsideLessRemoved()
  {
    // Given
    SoftwareSystem system = ShopWithBankAndMail();
    Integration callsBank = CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(BankId));
    system.AddIntegration(callsBank);
    PlanEntry describeShop = PlanEntry.For(Core.Planning.PlanItemRef.ForSystem(ShopId), PlanEntryChange.Changed, Fields((PlanFields.Description, "Sells things")));
    PlanEntry removeLink = PlanEntry.For(Core.Planning.PlanItemRef.ForLink(callsBank), PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(describeShop, removeLink));

    // When
    DiffFocusResult<ItemId> focus = DiffFocus.ForWorld(planned.Shown, planned);

    // Then
    Assert.False(focus.IsOutside(BankId));
    Assert.True(focus.IsOutsideLessRemoved(BankId));
    Assert.False(focus.IsOutsideLessRemoved(ShopId));
  }

  [Fact]
  public void ForWorld_PlanWithNoChanges_PutsTheSystemOutside()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(ShopWithBankAndMail(), PlanWith());

    // When
    DiffFocusResult<ItemId> focus = DiffFocus.ForWorld(planned.Shown, planned);

    // Then
    Assert.True(focus.IsOutside(ShopId));
  }

  private static SoftwareSystem ShopWithBankAndMail()
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddExternalSystem(BankId, "Bank", null);
    system.AddExternalSystem(MailId, "Mail", null);
    return system;
  }

  private static Integration CallsOutTo(LinkEnd source, LinkEnd target)
  {
    return new Integration(
      source,
      IntegrationCatalog.SystemDependencyId,
      target,
      IntegrationCatalog.SystemDependencyTargetId,
      IntegrationCatalog.CallsOutToId);
  }

  private static FlowTreeNode Step(string path, params FlowTreeNode[] below)
  {
    List<FlowTreeBranch> branches = new List<FlowTreeBranch>();
    if (below.Length > 0)
    {
      branches.Add(new FlowTreeBranch(null, below));
    }

    return new FlowTreeNode(path, path, FlowNodeKind.MemberUse, path, null, null, branches, null, 0);
  }

  private static PlanStatusSet StatusWhenPathIs(FlowTreeNode node, string changedPath)
  {
    if (node.Path == changedPath)
    {
      return Modified;
    }

    return PlanStatusSet.Unchanged;
  }

  private static PlanStatusSet RemovedWhenPathIs(FlowTreeNode node, string removedPath)
  {
    if (node.Path == removedPath)
    {
      return Removed;
    }

    return PlanStatusSet.Unchanged;
  }

  private static CodeMapBox Box(string name, PlanStatusSet status, params CodeMapBox[] children)
  {
    CodeBoxKey key = new CodeBoxKey(Owner, CodeKey.Parse("T:" + name));
    bool isExpanded = children.Length > 0;
    return new CodeMapBox(key, name, "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, isExpanded, false, children, null, PlanStatus: status);
  }

  private static CodeMapLine Line(CodeMapBox from, CodeMapBox to, bool isRollUp = false)
  {
    return new CodeMapLine(from.Key, to.Key, null, isRollUp, 1, null, Array.Empty<CodePatternCount>());
  }

  private static CodeMapLine ChangedLine(CodeMapBox from, CodeMapBox to)
  {
    return Line(from, to) with { PlanStatus = Modified };
  }

  private static CodeMapLine WhollyRemovedLine(CodeMapBox from, CodeMapBox to)
  {
    return Line(from, to) with { PlanStatus = Removed, IsWhollyRemoved = true };
  }

  private static CodeMap Map(IReadOnlyList<CodeMapBox> boxes, IReadOnlyList<CodeMapLine> lines)
  {
    return new CodeMap(boxes, lines, Array.Empty<CodeCrumb>());
  }
}
