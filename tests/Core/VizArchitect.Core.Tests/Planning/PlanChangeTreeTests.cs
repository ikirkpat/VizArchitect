using VizArchitect.CodePort;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Core.Tests.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.Planning.OverlayMergeTests;

namespace VizArchitect.Core.Tests.Planning;

public class PlanChangeTreeTests
{
  private static readonly ItemId LoggingId = ItemId.Parse("logging");
  private static readonly ItemId DataId = ItemId.Parse("data");

  [Fact]
  public void Build_RemovalWithLinksAndStepsIntoIt_ListsOnlyTheRemoval()
  {
    // Given
    PlanEntry removesStore = PlanEntry.For(FollowPlans.Store, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(removesStore));

    // When
    List<PlanChangeNode> listed = Flattened(planned.ChangeTree());

    // Then
    Assert.Contains(listed, node => node.Item == FollowPlans.Store);
    Assert.DoesNotContain(listed, node => node.Item.IsLink || node.Item.IsFlowStep);
    Assert.DoesNotContain(listed, node => node.Item == FollowPlans.Checkout || node.Item == FollowPlans.RunPlace);
  }

  [Fact]
  public void Build_SignatureChange_ListsOnlyTheMember()
  {
    // Given
    string parametersField = PlanFields.DetailPrefix + FakeCodePlanningHelp.ParametersField;
    PlanEntry reSignsLoad = PlanEntry.For(FollowPlans.LoadPlace, PlanEntryChange.Changed, Fields((parametersField, "int id")));
    SignatureRule signature = SignatureRule.For(new PlanningHelpFinder(new ICodePlanningHelp[] { new FakeCodePlanningHelp() }));
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(reSignsLoad), signature);

    // When
    List<PlanChangeNode> listed = Flattened(planned.ChangeTree());

    // Then
    Assert.True(planned.StatusOf(FollowPlans.RunPlace).Has(PlanStatus.Modified));
    Assert.Contains(listed, node => node.Item == FollowPlans.Store);
    Assert.DoesNotContain(listed, node => node.Item.IsLink || node.Item.IsFlowStep);
    Assert.DoesNotContain(listed, node => node.Item == FollowPlans.Checkout || node.Item == FollowPlans.RunPlace);
  }

  private static List<PlanChangeNode> Flattened(IEnumerable<PlanChangeNode> nodes)
  {
    return nodes.SelectMany(node => Flattened(node.Children).Prepend(node)).ToList();
  }

  [Fact]
  public void Build_AFollowedLink_IsListedUnderItsNewSource()
  {
    // Given
    PlanEntry moved = PlanEntry.For(
      PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Helper),
      PlanEntryChange.Changed,
      Fields((PlanFields.Parent, null), (PlanFields.OwnerBuildUnitId, "domain")));
    PlannedSystem planned = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(moved));
    Integration followed = CodeMaps.CodeMapBuilderTests.Calls(CodeMoveSystems.PayOwner, CodeMoveSystems.Send.Value, CodeMoveSystems.DomainOwner, CodeMoveSystems.Format.Value, ItemKind.Member);

    // When
    IReadOnlyList<PlanChangeNode> tree = planned.ChangeTree();

    // Then
    IReadOnlyList<PlanItemRef> path = PathTo(tree, PlanItemRef.ForLink(followed));
    Assert.Contains(PlanItemRef.ForBuildUnit(CodeMoveSystems.BillingId, CodeMoveSystems.PayId), path);
  }

  // The places from the top of the tree down to the node of this place; empty when it isn't there.
  private static IReadOnlyList<PlanItemRef> PathTo(IReadOnlyList<PlanChangeNode> nodes, PlanItemRef place)
  {
    foreach (PlanChangeNode node in nodes)
    {
      if (node.Item == place)
      {
        return new[] { node.Item };
      }

      IReadOnlyList<PlanItemRef> below = PathTo(node.Children, place);
      if (below.Count > 0)
      {
        return below.Prepend(node.Item).ToList();
      }
    }

    return Array.Empty<PlanItemRef>();
  }

  [Fact]
  public void Build_MarksOwnChanges()
  {
    // Given
    CodeKey basketKey = CodeKey.Parse("T:Shop.Basket");
    PlanItemRef basket = PlanItemRef.ForCode(ItemKind.Type, FollowPlans.Api, basketKey);

    PlanEntry addsBasket = PlanEntry.For(
      basket,
      PlanEntryChange.Added,
      Fields((PlanFields.Name, "Basket"), (PlanFields.KindLabel, "«class»"), (PlanFields.Parent, FollowPlans.ShopKey.Value)));

    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(addsBasket));

    // When
    IReadOnlyList<PlanChangeNode> tree = planned.ChangeTree();

    // Then
    List<PlanChangeNode> listed = Flattened(tree);
    Assert.True(Assert.Single(listed, node => node.Item == basket).IsOwnChange);
    Assert.Equal(4, listed.Count(node => !node.IsOwnChange));
    Assert.Equal(5, listed.Count);
  }

  [Fact]
  public void Build_TypeStandsInForMemberChange()
  {
    // Given
    PlanEntry renamesLoad = PlanEntry.For(FollowPlans.LoadPlace, PlanEntryChange.Changed, Fields((PlanFields.Name, "Fetch()")));
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(renamesLoad));

    // When
    List<PlanChangeNode> listed = Flattened(planned.ChangeTree());

    // Then
    Assert.True(Assert.Single(listed, node => node.Item == FollowPlans.Store).IsOwnChange);
    Assert.All(listed.Where(node => node.Item != FollowPlans.Store), node => Assert.False(node.IsOwnChange));
  }

  [Fact]
  public void Build_FlowOnlyChangeMarksStepsNotMethodOrType()
  {
    // Given
    PlanItemRef step = PlanItemRef.ForFlowStep(FollowPlans.Api, FollowPlans.RunKey, "p1");
    IReadOnlyDictionary<string, string?> stepFields = FlowStepEntry.FieldsFor(FlowNodeKind.MemberUse, FollowPlans.Load, null, null, new FlowStepPlace(null, 0, "0"));
    PlanEntry addsStep = PlanEntry.For(step, PlanEntryChange.Added, stepFields);
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(addsStep));

    // When
    List<PlanChangeNode> listed = Flattened(planned.ChangeTree());

    // Then
    Assert.True(Assert.Single(listed, node => node.Item == step).IsOwnChange);
    Assert.False(Assert.Single(listed, node => node.Item == FollowPlans.RunPlace).IsOwnChange);
    Assert.False(Assert.Single(listed, node => node.Item == FollowPlans.Checkout).IsOwnChange);
  }

  [Fact]
  public void Build_MarksFlaggedAndFollowedLinks()
  {
    // Given
    PlanItemRef helper = PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Helper);
    PlanEntry movesToGone = PlanEntry.For(helper, PlanEntryChange.Changed, Fields((PlanFields.Parent, null), (PlanFields.OwnerBuildUnitId, "gone")));
    PlanEntry movesToDomain = PlanEntry.For(helper, PlanEntryChange.Changed, Fields((PlanFields.Parent, null), (PlanFields.OwnerBuildUnitId, "domain")));
    PlannedSystem flagged = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(movesToGone));
    PlannedSystem moved = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(movesToDomain));
    Integration followed = CodeMaps.CodeMapBuilderTests.Calls(CodeMoveSystems.PayOwner, CodeMoveSystems.Send.Value, CodeMoveSystems.DomainOwner, CodeMoveSystems.Format.Value, ItemKind.Member);

    // When
    List<PlanChangeNode> flaggedListed = Flattened(flagged.ChangeTree());
    List<PlanChangeNode> movedListed = Flattened(moved.ChangeTree());

    // Then
    Assert.Single(flagged.Flags);
    Assert.True(Assert.Single(flaggedListed, node => node.Item == helper).IsOwnChange);
    Assert.True(Assert.Single(movedListed, node => node.Item == PlanItemRef.ForLink(followed)).IsOwnChange);
  }

  [Fact]
  public void Tree_ListsMembershipChangesUnderTheirGroup()
  {
    // Given
    SoftwareSystem actual = ShopWithPackages("Serilog", "NLog");
    actual.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, null);
    actual.AddPackageGroup(DataId, "Data", null, new[] { "NLog" }, null);
    PlanEntry joins = PlanEntry.For(PlanItemRef.ForPackageMembership("NLog"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, "logging")));
    PlanEntry leaves = PlanEntry.For(PlanItemRef.ForPackageMembership("Serilog"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, null)));
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(joins));
    PlannedSystem plannedLeave = OverlayMerge.Build(actual, PlanWith(leaves));

    // When
    PlanChangeNode root = Assert.Single(planned.ChangeTree());
    PlanChangeNode leaveRoot = Assert.Single(plannedLeave.ChangeTree());

    // Then
    PlanChangeNode logging = Assert.Single(root.Children, node => node.Item == PlanItemRef.ForPackageGroup(LoggingId));
    PlanChangeNode nlog = Assert.Single(logging.Children);
    Assert.Equal("NLog", nlog.Name);
    Assert.Equal(PlanItemRef.ForPackageMembership("NLog"), nlog.Item);
    PlanChangeNode serilog = Assert.Single(leaveRoot.Children);
    Assert.Equal(PlanItemRef.ForPackageMembership("Serilog"), serilog.Item);
  }

  [Fact]
  public void Build_APackageTakenOutOfAGroup_IsListedUnderTheSystem()
  {
    // Given
    SoftwareSystem actual = ShopWithPackages("Serilog", "Dapper");
    actual.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog", "Dapper" }, null);
    PlanEntry dapperLeaves = PlanEntry.For(PlanItemRef.ForPackageMembership("Dapper"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, null)));
    PlanEntry renamed = PlanEntry.For(PlanItemRef.ForPackageGroup(LoggingId), PlanEntryChange.Changed, Fields((PlanFields.Name, "Log writers")));
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(dapperLeaves, renamed));

    // When
    PlanChangeNode root = Assert.Single(planned.ChangeTree());

    // Then
    PlanChangeNode group = Assert.Single(root.Children, node => node.Item == PlanItemRef.ForPackageGroup(LoggingId));
    Assert.Empty(group.Children);
    Assert.Contains(root.Children, node => node.Item == PlanItemRef.ForPackageMembership("Dapper"));
  }

  [Fact]
  public void Build_ListsPlacementsUnderTheirRegion()
  {
    // Given
    PlanItemRef orders = PlanItemRef.ForRegionPlacement(RegionPlans.Orders);
    PlanItemRef billing = PlanItemRef.ForRegionPlacement(RegionPlans.Billing);
    PlanEntry takenOut = PlanEntry.For(orders, PlanEntryChange.Changed, Fields((PlanFields.RegionId, null)));
    PlanEntry placed = PlanEntry.For(billing, PlanEntryChange.Changed, Fields((PlanFields.RegionId, "first")));
    PlannedSystem planned = OverlayMerge.Build(RegionPlans.Shop(), PlanWith(takenOut, placed));

    // When
    PlanChangeNode root = Assert.Single(planned.ChangeTree());

    // Then
    PlanChangeNode domain = Assert.Single(root.Children);
    Assert.Equal((PlanItemRef.ForRegion(RegionPlans.DomainId), "Domain", "«region»"), (domain.Item, domain.Name, domain.KindLabel));
    PlanChangeNode first = Assert.Single(domain.Children, node => node.Item == PlanItemRef.ForRegion(RegionPlans.FirstId));
    PlanChangeNode billingNode = Assert.Single(first.Children);
    Assert.Equal((billing, "Billing", "«component»"), (billingNode.Item, billingNode.Name, billingNode.KindLabel));
    PlanChangeNode ordersNode = Assert.Single(domain.Children, node => node.Item == orders);
    Assert.Equal("taken out of Domain", ordersNode.What);
  }
}
