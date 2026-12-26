using VizArchitect.CodePort;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Core.Tests.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.Planning.OverlayMergeTests;

namespace VizArchitect.Core.Tests.Planning;

public class PlannedSystemTests
{
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly PlanItemRef Billing = PlanItemRef.ForComponent(BillingId);
  private static readonly PlanItemRef Core = PlanItemRef.ForBuildUnit(BillingId, ItemId.Parse("core"));
  private static readonly PlanItemRef TheSystem = PlanItemRef.ForSystem(ItemId.Parse("shop"));
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
  private static readonly ItemId LoggingId = ItemId.Parse("logging");
  private static readonly PlanItemRef Logging = PlanItemRef.ForPackageGroup(LoggingId);
  private static readonly PlanItemRef Dapper = PlanItemRef.ForPackageMembership("Dapper");

  [Fact]
  public void StatusOf_AddedIsNew()
  {
    // Given
    PlanItemRef shipping = PlanItemRef.ForComponent(ItemId.Parse("shipping"));
    PlannedSystem planned = PlannedShop(PlanEntry.For(shipping, PlanEntryChange.Added, Fields((PlanFields.Name, "Shipping"))));

    // When
    PlanStatusSet status = planned.StatusOf(shipping);

    // Then
    Assert.Equal(new[] { PlanStatus.New }, status.Statuses);
  }

  [Fact]
  public void StatusOf_InsideAnAddedItem_IsNew()
  {
    // Given
    ItemId shippingId = ItemId.Parse("shipping");
    PlanItemRef shipping = PlanItemRef.ForComponent(shippingId);
    PlanItemRef shippingApi = PlanItemRef.ForBuildUnit(shippingId, ItemId.Parse("api"));
    PlannedSystem planned = PlannedShop(
      PlanEntry.For(shipping, PlanEntryChange.Added, Fields((PlanFields.Name, "Shipping"))),
      PlanEntry.For(shippingApi, PlanEntryChange.Added, Fields((PlanFields.Name, "Api"))));

    // When
    PlanStatusSet status = planned.StatusOf(shippingApi);

    // Then
    Assert.Equal(new[] { PlanStatus.New }, status.Statuses);
  }

  [Fact]
  public void StatusOf_RemovedIsRemoved_AndSoIsEverythingInside()
  {
    // Given
    PlannedSystem planned = PlannedShop(PlanEntry.For(Billing, PlanEntryChange.Removed, Fields()));

    // When
    PlanStatusSet component = planned.StatusOf(Billing);
    PlanStatusSet inside = planned.StatusOf(Core);

    // Then
    Assert.Equal(new[] { PlanStatus.Removed }, component.Statuses);
    Assert.Equal(new[] { PlanStatus.Removed }, inside.Statuses);
  }

  [Fact]
  public void StatusOf_AskedTwice_GivesTheSameStatuses()
  {
    // Given
    PlannedSystem planned = PlannedShop(PlanEntry.For(Billing, PlanEntryChange.Removed, Fields()));
    PlanStatusSet first = planned.StatusOf(Core);

    // When
    PlanStatusSet second = planned.StatusOf(Core);

    // Then
    Assert.Equal(new[] { PlanStatus.Removed }, first.Statuses);
    Assert.Equal(first.Statuses, second.Statuses);
    Assert.Equal(first.Problem, second.Problem);
  }

  [Fact]
  public void StatusOf_RenamedIsRenamed()
  {
    // Given
    PlannedSystem planned = PlannedShop(PlanEntry.For(Billing, PlanEntryChange.Changed, Fields((PlanFields.Name, "Payments"))));

    // When
    PlanStatusSet status = planned.StatusOf(Billing);

    // Then
    Assert.Equal(new[] { PlanStatus.Renamed }, status.Statuses);
  }

  [Fact]
  public void StatusOf_OtherFieldsIsModified()
  {
    // Given
    PlannedSystem planned = PlannedShop(PlanEntry.For(Billing, PlanEntryChange.Changed, Fields((PlanFields.Description, "Bills"))));

    // When
    PlanStatusSet status = planned.StatusOf(Billing);

    // Then
    Assert.Equal(new[] { PlanStatus.Modified }, status.Statuses);
  }

  [Fact]
  public void StatusOf_AParentOfAChangeIsModified_UpToTheSystem()
  {
    // Given
    PlannedSystem planned = PlannedShop(PlanEntry.For(Core, PlanEntryChange.Changed, Fields((PlanFields.Name, "Kernel"))));

    // When
    PlanStatusSet buildUnit = planned.StatusOf(Core);
    PlanStatusSet component = planned.StatusOf(Billing);
    PlanStatusSet system = planned.StatusOf(TheSystem);

    // Then
    Assert.Equal(new[] { PlanStatus.Renamed }, buildUnit.Statuses);
    Assert.Equal(new[] { PlanStatus.Modified }, component.Statuses);
    Assert.Equal(new[] { PlanStatus.Modified }, system.Statuses);
  }

  [Fact]
  public void StatusOf_UntouchedIsUnchanged()
  {
    // Given
    PlannedSystem planned = PlannedShop(PlanEntry.For(Billing, PlanEntryChange.Changed, Fields((PlanFields.Name, "Payments"))));

    // When
    PlanStatusSet status = planned.StatusOf(PlanItemRef.ForComponent(ItemId.Parse("orders")));

    // Then
    Assert.Equal(new[] { PlanStatus.Unchanged }, status.Statuses);
    Assert.Null(status.Problem);
  }

  [Fact]
  public void StatusOf_AnItemWhoseEntryIsFlagged_CarriesTheProblem()
  {
    // Given
    PlannedSystem planned = PlannedShop(PlanEntry.For(Billing, PlanEntryChange.Changed, Fields((PlanFields.Name, "Orders"))));

    // When
    PlanStatusSet status = planned.StatusOf(Billing);

    // Then
    Assert.Equal(new[] { PlanStatus.Unchanged }, status.Statuses);
    Assert.Contains("Orders", status.Problem);
  }

  [Fact]
  public void StatusOf_MovedIsMoved()
  {
    // Given
    PlannedSystem planned = PlannedShop(PlanEntry.For(Core, PlanEntryChange.Changed, Fields((PlanFields.ComponentId, "orders"))));

    // When
    PlanStatusSet status = planned.StatusOf(planned.ShownPlaceOf(Core));

    // Then
    Assert.Equal(PlanItemRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("core")), planned.ShownPlaceOf(Core));
    Assert.Equal(new[] { PlanStatus.Moved }, status.Statuses);
  }

  [Fact]
  public void StatusOf_RenamedAndMovedHasBoth()
  {
    // Given
    PlannedSystem planned = PlannedShop(PlanEntry.For(Core, PlanEntryChange.Changed, Fields((PlanFields.Name, "Kernel"), (PlanFields.ComponentId, "orders"))));

    // When
    PlanStatusSet status = planned.StatusOf(planned.ShownPlaceOf(Core));

    // Then
    Assert.Equal(new[] { PlanStatus.Renamed, PlanStatus.Moved }, status.Statuses);
  }

  [Fact]
  public void ChangeTree_FollowsTheMap()
  {
    // Given
    PlanItemRef shipping = PlanItemRef.ForComponent(ItemId.Parse("shipping"));
    PlannedSystem planned = PlannedShop(
      PlanEntry.For(Core, PlanEntryChange.Changed, Fields((PlanFields.Name, "Kernel"))),
      PlanEntry.For(shipping, PlanEntryChange.Added, Fields((PlanFields.Name, "Shipping"))));

    // When
    IReadOnlyList<PlanChangeNode> tree = planned.ChangeTree();

    // Then
    PlanChangeNode system = Assert.Single(tree);
    Assert.Equal(TheSystem, system.Item);
    Assert.Equal(new[] { PlanStatus.Modified }, system.Status.Statuses);
    Assert.Equal(new[] { "Billing", "Shipping" }, system.Children.Select(node => node.Name));
    PlanChangeNode billing = system.Children[0];
    Assert.Equal("«component»", billing.KindLabel);
    PlanChangeNode kernel = Assert.Single(billing.Children);
    Assert.Equal(Core, kernel.Item);
    Assert.Equal("Kernel", kernel.Name);
    Assert.Equal(new[] { PlanStatus.Renamed }, kernel.Status.Statuses);
    Assert.Equal("renamed from Core", kernel.What);
    Assert.Equal(new[] { PlanStatus.New }, system.Children[1].Status.Statuses);
  }

  [Fact]
  public void ChangeTree_AFlaggedAddedEntry_IsListedWithItsProblem()
  {
    // Given
    PlanItemRef shipping = PlanItemRef.ForComponent(ItemId.Parse("shipping"));
    PlannedSystem planned = PlannedShop(PlanEntry.For(shipping, PlanEntryChange.Added, Fields((PlanFields.Name, "Billing"))));

    // When
    IReadOnlyList<PlanChangeNode> tree = planned.ChangeTree();

    // Then
    PlanChangeNode added = Assert.Single(Assert.Single(tree).Children);
    Assert.Equal(shipping, added.Item);
    Assert.Equal("Billing", added.Name);
    Assert.Equal(new[] { PlanStatus.New }, added.Status.Statuses);
    Assert.Equal(Assert.Single(planned.Flags).Reason, added.Status.Problem);
  }

  [Fact]
  public void ChangeTree_AMemberChange_ShowsItsTypeOnly()
  {
    // Given
    PlanItemRef save = PlanItemRef.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));
    PlanEntry described = PlanEntry.For(save, PlanEntryChange.Changed, Fields((PlanFields.Description, "Saves the order")));
    PlannedSystem planned = OverlayMerge.Build(CodeMaps.CodeMapBuilderTests.SystemWithApiCode(), PlanWith(described));

    // When
    IReadOnlyList<PlanChangeNode> tree = planned.ChangeTree();

    // Then
    PlanChangeNode order = Leaf(Assert.Single(tree));
    Assert.Equal(PlanItemRef.ForCode(ItemKind.Type, Api, CodeKey.Parse("T:Shop.Orders.Order")), order.Item);
    Assert.Equal("Order", order.Name);
    Assert.Equal("«class»", order.KindLabel);
    Assert.Equal(new[] { PlanStatus.Modified }, order.Status.Statuses);
    Assert.Equal(new[] { "Shop", "Orders", "Orders API", "Shop", "Orders", "Order" }, PathTo(Assert.Single(tree), order));
  }

  [Fact]
  public void ChangeTree_ARemovedBox_HasNoChildren()
  {
    // Given
    PlannedSystem planned = PlannedShop(
      PlanEntry.For(Core, PlanEntryChange.Changed, Fields((PlanFields.Name, "Kernel"))),
      PlanEntry.For(Billing, PlanEntryChange.Removed, Fields()));

    // When
    IReadOnlyList<PlanChangeNode> tree = planned.ChangeTree();

    // Then
    PlanChangeNode billing = Assert.Single(Assert.Single(tree).Children);
    Assert.Equal(Billing, billing.Item);
    Assert.Equal(new[] { PlanStatus.Removed }, billing.Status.Statuses);
    Assert.Empty(billing.Children);
  }

  [Fact]
  public void ChangeTree_ALine_SitsUnderItsLevelWithItsSourceAsBox()
  {
    // Given
    LinkEnd save = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));
    LinkEnd run = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Root.Run"));
    Integration calls = new Integration(save, IntegrationCatalog.ReferenceId, run, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    PlanEntry added = PlanEntry.For(PlanItemRef.ForLink(calls), PlanEntryChange.Added, Fields());
    PlannedSystem planned = OverlayMerge.Build(CodeMaps.CodeMapBuilderTests.SystemWithApiCode(), PlanWith(added));

    // When
    IReadOnlyList<PlanChangeNode> tree = planned.ChangeTree();

    // Then
    PlanChangeNode line = Leaf(Assert.Single(tree));
    Assert.True(line.Item.IsLink);
    Assert.Equal("Save() → Run()", line.Name);
    Assert.Equal(new[] { PlanStatus.New }, line.Status.Statuses);
    Assert.Equal(new[] { "Shop", "Orders", "Orders API", "Shop", "Orders", "Order", "Save() → Run()" }, PathTo(Assert.Single(tree), line));
  }

  [Fact]
  public void ChangeTree_RenameAndMove_WhatSaysBoth()
  {
    // Given
    PlannedSystem planned = PlannedShop(PlanEntry.For(Core, PlanEntryChange.Changed, Fields((PlanFields.Name, "Kernel"), (PlanFields.ComponentId, "orders"))));

    // When
    IReadOnlyList<PlanChangeNode> tree = planned.ChangeTree();

    // Then
    PlanChangeNode orders = Assert.Single(Assert.Single(tree).Children);
    PlanChangeNode kernel = Assert.Single(orders.Children);
    Assert.Equal(new[] { PlanStatus.Renamed, PlanStatus.Moved }, kernel.Status.Statuses);
    Assert.Equal("renamed from Core, moved from Billing", kernel.What);
  }

  [Fact]
  public void ChangeTree_NoChanges_IsEmpty()
  {
    // Given
    PlannedSystem planned = PlannedShop();

    // When
    IReadOnlyList<PlanChangeNode> tree = planned.ChangeTree();

    // Then
    Assert.Empty(tree);
  }

  // The one node at the bottom of a tree with one change.
  private static PlanChangeNode Leaf(PlanChangeNode node)
  {
    while (node.Children.Count > 0)
    {
      node = Assert.Single(node.Children);
    }

    return node;
  }

  private static IReadOnlyList<string> PathTo(PlanChangeNode root, PlanChangeNode target)
  {
    List<string> names = new List<string> { root.Name };
    PlanChangeNode node = root;
    while (node != target)
    {
      node = Assert.Single(node.Children);
      names.Add(node.Name);
    }

    return names;
  }

  [Fact]
  public void Tree_StepAndLinkEntries_SitUnderTheirMethod()
  {
    // Given
    PlanItemRef step = PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "p1");
    PlanEntry added = PlanEntry.For(step, PlanEntryChange.Added, FlowStepEntry.FieldsFor(FlowNodeKind.MemberUse, FlowPlans.Load, null, null, new FlowStepPlace(null, 0, "0")));
    PlanEntry link = PlanEntry.For(PlanItemRef.ForLink(FlowPlans.Calls(FlowPlans.Run, FlowPlans.Load)), PlanEntryChange.Added, Fields());
    PlannedSystem planned = OverlayMerge.Build(FlowPlans.Shop(), PlanWith(added, link));

    // When
    IReadOnlyList<PlanChangeNode> tree = planned.ChangeTree();

    // Then
    PlanChangeNode system = Assert.Single(tree);
    PlanChangeNode method = Assert.Single(Assert.Single(Assert.Single(Assert.Single(system.Children).Children).Children).Children);
    Assert.Equal("Run()", method.Name);
    Assert.Equal(new[] { PlanStatus.Modified }, method.Status.Statuses);
    Assert.Equal(new[] { "Load()", "Run() → Load()" }, method.Children.Select(child => child.Name));
    Assert.Equal(PlanChangeTree.FlowStepKindLabelOf(FlowNodeKind.MemberUse), method.Children[0].KindLabel);
  }

  [Fact]
  public void StatusOf_AGroupThatOnlyLostAPackage_IsUnchanged()
  {
    // Given
    PlanEntry dapperLeaves = PlanEntry.For(Dapper, PlanEntryChange.Changed, Fields((PlanFields.GroupId, null)));
    PlannedSystem planned = OverlayMerge.Build(ShopWithLogging(), PlanWith(dapperLeaves));

    // When
    PlanStatusSet status = planned.StatusOf(Logging);

    // Then
    Assert.Equal(new[] { PlanStatus.Unchanged }, status.Statuses);
  }

  [Fact]
  public void EntriesInside_AGroup_LeavesOutPackagesThatLeftIt()
  {
    // Given
    PlanEntry dapperLeaves = PlanEntry.For(Dapper, PlanEntryChange.Changed, Fields((PlanFields.GroupId, null)));
    PlanEntry renamed = PlanEntry.For(Logging, PlanEntryChange.Changed, Fields((PlanFields.Name, "Log writers")));
    PlannedSystem planned = OverlayMerge.Build(ShopWithLogging(), PlanWith(dapperLeaves, renamed));

    // When
    IReadOnlyList<PlanEntry> inside = planned.EntriesInside(Logging);

    // Then
    Assert.Equal(new[] { renamed }, inside);
  }

  // Group "logging" holds Serilog and Dapper.
  private static SoftwareSystem ShopWithLogging()
  {
    SoftwareSystem actual = ShopWithPackages("Serilog", "Dapper");
    actual.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog", "Dapper" }, null);
    return actual;
  }

  [Fact]
  public void ASavedMoveThatNowMakesABuildUnitLoop_IsFlaggedWithTheLoop()
  {
    // Given
    SoftwareSystem actual = CodeMoveSystems.Shop();
    BuildUnitCode domainCode = actual.Components[0].BuildUnits[1].Code!;
    Integration placeCallsSend = CodeMaps.CodeMapBuilderTests.Calls(CodeMoveSystems.DomainOwner, CodeMoveSystems.Place.Value, CodeMoveSystems.PayOwner, CodeMoveSystems.Send.Value, ItemKind.Member);
    actual.SetBuildUnitCode(CodeMoveSystems.OrdersId, CodeMoveSystems.DomainId, new BuildUnitCode(domainCode.LastGeneratedAt, null, domainCode.Nodes, new[] { placeCallsSend }, true));
    PlanEntry moved = PlanEntry.For(
      PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Page),
      PlanEntryChange.Changed,
      Fields((PlanFields.Parent, null), (PlanFields.OwnerComponentId, "billing"), (PlanFields.OwnerBuildUnitId, "pay")));

    // When
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(moved));

    // Then
    PlanFlag flag = Assert.Single(planned.Flags);
    Assert.Equal("This would make a loop: Pay → Domain → Pay.", flag.Reason);
  }

  [Fact]
  public void ASavedMoveWhoseNewOwnerIsGone_IsFlagged()
  {
    // Given
    PlanEntry moved = PlanEntry.For(
      PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Helper),
      PlanEntryChange.Changed,
      Fields((PlanFields.Parent, null), (PlanFields.OwnerBuildUnitId, "gone")));

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(moved));

    // Then
    Assert.Single(planned.Flags);
    Assert.NotNull(planned.Shown.CodeNodeOf(CodeMoveSystems.WebOwner, CodeMoveSystems.Helper));
  }

  [Fact]
  public void StatusOf_AnItemWithOwnerFields_IsMoved()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(HelperToDomain()));

    // When
    PlanStatusSet status = planned.StatusOf(PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.DomainOwner, CodeMoveSystems.Helper));

    // Then
    Assert.True(status.Has(PlanStatus.Moved));
  }

  [Fact]
  public void StatusOf_ACodeLinkWhoseShownEndsDiffer_IsMoved()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(HelperToDomain()));
    Integration followed = CodeMaps.CodeMapBuilderTests.Calls(CodeMoveSystems.PayOwner, CodeMoveSystems.Send.Value, CodeMoveSystems.DomainOwner, CodeMoveSystems.Format.Value, ItemKind.Member);

    // When
    PlanStatusSet status = planned.StatusOf(PlanItemRef.ForLink(followed));

    // Then
    Assert.Equal(new[] { PlanStatus.Moved }, status.Statuses);
  }

  [Fact]
  public void StatusOf_TheOldOwnerAndItsComponent_AreModified()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(HelperToPay()));

    // When
    PlanStatusSet oldOwner = planned.StatusOf(PlanItemRef.ForBuildUnit(CodeMoveSystems.OrdersId, CodeMoveSystems.WebId));
    PlanStatusSet oldComponent = planned.StatusOf(PlanItemRef.ForComponent(CodeMoveSystems.OrdersId));

    // Then
    Assert.True(oldOwner.Has(PlanStatus.Modified));
    Assert.True(oldComponent.Has(PlanStatus.Modified));
  }

  [Fact]
  public void StatusOf_ATaggedLinkEntry_IsNewOrRemoved()
  {
    // Given
    PlanItemRef helper = PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Helper);
    Integration needed = CodeMoveSystems.SavedReference(CodeMoveSystems.PayUnit, CodeMoveSystems.DomainUnit) with { IsFromCode = true };
    Integration unused = CodeMoveSystems.SavedReference(CodeMoveSystems.PayUnit, CodeMoveSystems.WebUnit);
    IReadOnlyList<PlanEntry> entries = PlanEditor.FollowMoveLinks(new[] { HelperToDomain() }, helper, new[] { needed }, new[] { unused });

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(entries.ToArray()));

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal(new[] { PlanStatus.New }, planned.StatusOf(PlanItemRef.ForLink(needed)).Statuses);
    Assert.Equal(new[] { PlanStatus.Removed }, planned.StatusOf(PlanItemRef.ForLink(unused)).Statuses);
  }

  private static PlanEntry HelperToDomain()
  {
    return PlanEntry.For(
      PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Helper),
      PlanEntryChange.Changed,
      Fields((PlanFields.Parent, null), (PlanFields.OwnerBuildUnitId, "domain")));
  }

  private static PlanEntry HelperToPay()
  {
    return PlanEntry.For(
      PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Helper),
      PlanEntryChange.Changed,
      Fields((PlanFields.Parent, null), (PlanFields.OwnerComponentId, "billing"), (PlanFields.OwnerBuildUnitId, "pay")));
  }

  private static PlannedSystem PlannedShop(params PlanEntry[] entries) => OverlayMerge.Build(Shop(), PlanWith(entries));

  [Fact]
  public void StatusOf_SavedLinkIntoARemovedBuildUnit_IsRemoved()
  {
    // Given
    Integration apiToCore = FollowPlans.PackageReference(FollowPlans.ApiUnit, FollowPlans.CoreUnit);
    PlanEntry removesCore = PlanEntry.For(FollowPlans.CoreBuildUnit, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(removesCore));

    // When
    PlanStatusSet status = planned.StatusOf(PlanItemRef.ForLink(apiToCore));

    // Then
    Assert.Equal(new[] { PlanStatus.Removed }, status.Statuses);
  }

  [Fact]
  public void StatusOf_CallsLinkIntoAMemberOfARemovedType_IsRemoved()
  {
    // Given
    PlanEntry removesStore = PlanEntry.For(FollowPlans.Store, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(removesStore));

    // When
    PlanStatusSet status = planned.StatusOf(PlanItemRef.ForLink(FollowPlans.RunCallsLoad()));

    // Then
    Assert.Equal(new[] { PlanStatus.Removed }, status.Statuses);
  }

  [Fact]
  public void StatusOf_CallsLinkIntoARemovedPackage_IsRemoved()
  {
    // Given
    Integration runCallsRead = FollowPlans.Calls(FollowPlans.Run, FollowPlans.Read);
    PlanEntry removesJson = PlanEntry.For(FollowPlans.JsonPackage, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(removesJson));

    // When
    PlanStatusSet status = planned.StatusOf(PlanItemRef.ForLink(runCallsRead));

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal(new[] { PlanStatus.Removed }, status.Statuses);
  }

  [Fact]
  public void StatusOf_LinkThePlanAddsIntoARemovedItem_StaysNew()
  {
    // Given
    Integration webToCore = FollowPlans.PackageReference(FollowPlans.WebUnit, FollowPlans.CoreUnit);
    PlanEntry addsLink = PlanEntry.For(PlanItemRef.ForLink(webToCore), PlanEntryChange.Added, Fields());
    PlanEntry removesCore = PlanEntry.For(FollowPlans.CoreBuildUnit, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(addsLink, removesCore));

    // When
    PlanStatusSet status = planned.StatusOf(PlanItemRef.ForLink(webToCore));

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal(new[] { PlanStatus.New }, status.Statuses);
  }

  [Fact]
  public void StatusOf_LinkThePlanRemovesIntoARemovedItem_StaysRemoved()
  {
    // Given
    Integration apiToCore = FollowPlans.PackageReference(FollowPlans.ApiUnit, FollowPlans.CoreUnit);
    PlanEntry removesLink = PlanEntry.For(PlanItemRef.ForLink(apiToCore), PlanEntryChange.Removed, Fields());
    PlanEntry removesCore = PlanEntry.For(FollowPlans.CoreBuildUnit, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(removesLink, removesCore));

    // When
    PlanStatusSet status = planned.StatusOf(PlanItemRef.ForLink(apiToCore));

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal(new[] { PlanStatus.Removed }, status.Statuses);
  }

  [Fact]
  public void StatusOf_MemberUseOfARemovedMember_IsRemoved()
  {
    // Given
    PlanEntry removesLoad = PlanEntry.For(FollowPlans.LoadPlace, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(removesLoad));

    // When
    PlanStatusSet status = planned.StatusOf(FollowPlans.UsesLoadStep);

    // Then
    Assert.Equal(new[] { PlanStatus.Removed }, status.Statuses);
  }

  [Fact]
  public void StatusOf_MemberUseOfAMemberInsideARemovedType_IsRemoved()
  {
    // Given
    PlanEntry removesStore = PlanEntry.For(FollowPlans.Store, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(removesStore));

    // When
    PlanStatusSet status = planned.StatusOf(FollowPlans.UsesLoadStep);

    // Then
    Assert.Equal(new[] { PlanStatus.Removed }, status.Statuses);
  }

  [Fact]
  public void StatusOf_MemberUseOfAMemberThePlanMovesThenRemoves_IsRemoved()
  {
    // Given
    PlanEntry movesStore = PlanEntry.For(
      FollowPlans.Store,
      PlanEntryChange.Changed,
      Fields((PlanFields.Parent, null), (PlanFields.OwnerPackage, FollowPlans.JsonKey)));
    PlanItemRef movedLoad = PlanItemRef.ForCode(ItemKind.Member, FollowPlans.Json, FollowPlans.LoadKey);
    PlanEntry removesLoad = PlanEntry.For(movedLoad, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(movesStore, removesLoad));

    // When
    PlanStatusSet status = planned.StatusOf(FollowPlans.UsesLoadStep);

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal(new[] { PlanStatus.Removed }, status.Statuses);
  }

  [Fact]
  public void StatusOf_MemberUseThePlanAddsOfARemovedMember_StaysNew()
  {
    // Given
    PlanItemRef step = PlanItemRef.ForFlowStep(FollowPlans.Api, FollowPlans.RunKey, "p1");
    IReadOnlyDictionary<string, string?> stepFields = FlowStepEntry.FieldsFor(FlowNodeKind.MemberUse, FollowPlans.Load, null, null, new FlowStepPlace(null, 0, null));
    PlanEntry addsStep = PlanEntry.For(step, PlanEntryChange.Added, stepFields);
    PlanEntry removesLoad = PlanEntry.For(FollowPlans.LoadPlace, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(addsStep, removesLoad));

    // When
    PlanStatusSet status = planned.StatusOf(step);

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal(new[] { PlanStatus.New }, status.Statuses);
  }

  [Fact]
  public void StatusOf_TypeHoldingTheSourceOfALinkIntoARemovedItem_IsModified()
  {
    // Given
    PlanEntry removesStore = PlanEntry.For(FollowPlans.Store, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(removesStore));

    // When
    PlanStatusSet run = planned.StatusOf(FollowPlans.RunPlace);
    PlanStatusSet checkout = planned.StatusOf(FollowPlans.Checkout);
    PlanStatusSet buildUnit = planned.StatusOf(FollowPlans.ApiBuildUnit);

    // Then
    Assert.Equal(new[] { PlanStatus.Modified }, run.Statuses);
    Assert.Equal(new[] { PlanStatus.Modified }, checkout.Statuses);
    Assert.Equal(new[] { PlanStatus.Modified }, buildUnit.Statuses);
  }

  [Fact]
  public void StatusOf_CallsLinkToAMemberWhoseParametersChange_IsModified()
  {
    // Given
    PlannedSystem planned = PlannedFollowShop(LoadChanged((ParametersField, "int id")));

    // When
    PlanStatusSet status = planned.StatusOf(PlanItemRef.ForLink(FollowPlans.RunCallsLoad()));

    // Then
    Assert.Equal(new[] { PlanStatus.Modified }, status.Statuses);
  }

  [Fact]
  public void StatusOf_CallerOfARenamedMember_IsModified()
  {
    // Given
    PlannedSystem planned = PlannedFollowShop(LoadChanged((PlanFields.Id, "M:Shop.Store.Fetch"), (PlanFields.Name, "Fetch()")));

    // When
    PlanStatusSet run = planned.StatusOf(FollowPlans.RunPlace);
    PlanStatusSet checkout = planned.StatusOf(FollowPlans.Checkout);

    // Then
    Assert.Equal(new[] { PlanStatus.Modified }, run.Statuses);
    Assert.Equal(new[] { PlanStatus.Modified }, checkout.Statuses);
  }

  [Fact]
  public void StatusOf_MemberUseOfAMemberWhoseKindLabelChanges_IsModified()
  {
    // Given
    PlannedSystem planned = PlannedFollowShop(LoadChanged((PlanFields.KindLabel, "«property»")));

    // When
    PlanStatusSet status = planned.StatusOf(FollowPlans.UsesLoadStep);

    // Then
    Assert.Equal(new[] { PlanStatus.Modified }, status.Statuses);
  }

  [Fact]
  public void StatusOf_LinksAndCallersOfAMemberWhoseDescriptionChanges_AreUnchanged()
  {
    // Given
    PlannedSystem planned = PlannedFollowShop(LoadChanged((PlanFields.Description, "Loads the store")));

    // When
    PlanStatusSet link = planned.StatusOf(PlanItemRef.ForLink(FollowPlans.RunCallsLoad()));
    PlanStatusSet run = planned.StatusOf(FollowPlans.RunPlace);
    PlanStatusSet step = planned.StatusOf(FollowPlans.UsesLoadStep);

    // Then
    Assert.Equal(new[] { PlanStatus.Unchanged }, link.Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, run.Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, step.Statuses);
  }

  [Fact]
  public void StatusOf_RemovedLinkAndAddedCallerOfAReSignedMember_KeepTheirStatus()
  {
    // Given
    PlanItemRef runCallsLoad = PlanItemRef.ForLink(FollowPlans.RunCallsLoad());
    CodeKey payKey = CodeKey.Parse("M:Shop.Checkout.Pay");
    PlanItemRef pay = PlanItemRef.ForCode(ItemKind.Member, FollowPlans.Api, payKey);
    LinkEnd payEnd = LinkEnd.ForCode(ItemKind.Member, FollowPlans.Api, payKey);
    PlanItemRef payCallsLoad = PlanItemRef.ForLink(FollowPlans.Calls(payEnd, FollowPlans.Load));
    PlanItemRef payUsesLoad = PlanItemRef.ForFlowStep(FollowPlans.Api, payKey, "p1");
    IReadOnlyDictionary<string, string?> stepFields = FlowStepEntry.FieldsFor(FlowNodeKind.MemberUse, FollowPlans.Load, null, null, new FlowStepPlace(null, 0, null));
    PlannedSystem planned = PlannedFollowShop(
      LoadChanged((ParametersField, "int id")),
      PlanEntry.For(runCallsLoad, PlanEntryChange.Removed, Fields()),
      PlanEntry.For(pay, PlanEntryChange.Added, Fields((PlanFields.Name, "Pay()"), (PlanFields.KindLabel, "«method»"), (PlanFields.Parent, FollowPlans.CheckoutKey.Value))),
      PlanEntry.For(payCallsLoad, PlanEntryChange.Added, Fields()),
      PlanEntry.For(payUsesLoad, PlanEntryChange.Added, stepFields));

    // When
    PlanStatusSet removedLink = planned.StatusOf(runCallsLoad);
    PlanStatusSet addedCaller = planned.StatusOf(pay);
    PlanStatusSet addedLink = planned.StatusOf(payCallsLoad);
    PlanStatusSet addedStep = planned.StatusOf(payUsesLoad);

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal(new[] { PlanStatus.Removed }, removedLink.Statuses);
    Assert.Equal(new[] { PlanStatus.New }, addedCaller.Statuses);
    Assert.Equal(new[] { PlanStatus.New }, addedLink.Statuses);
    Assert.Equal(new[] { PlanStatus.New }, addedStep.Statuses);
  }

  [Fact]
  public void StatusOf_CallerWithItsOwnRename_IsRenamedAndModified()
  {
    // Given
    PlanEntry renamesRun = PlanEntry.For(FollowPlans.RunPlace, PlanEntryChange.Changed, Fields((PlanFields.Name, "Start()")));
    PlannedSystem planned = PlannedFollowShop(LoadChanged((ParametersField, "int id")), renamesRun);

    // When
    PlanStatusSet run = planned.StatusOf(FollowPlans.RunPlace);

    // Then
    Assert.True(run.Has(PlanStatus.Renamed));
    Assert.True(run.Has(PlanStatus.Modified));
  }

  private const string ParametersField = PlanFields.DetailPrefix + FakeCodePlanningHelp.ParametersField;

  private static PlanEntry LoadChanged(params (string Name, string? Value)[] fields)
  {
    return PlanEntry.For(FollowPlans.LoadPlace, PlanEntryChange.Changed, Fields(fields));
  }

  // The follow shop with a plan, under the signature rule the fake language help gives.
  private static PlannedSystem PlannedFollowShop(params PlanEntry[] entries)
  {
    PlanningHelpFinder help = new PlanningHelpFinder(new ICodePlanningHelp[] { new FakeCodePlanningHelp() });
    return OverlayMerge.Build(FollowPlans.Shop(), PlanWith(entries), SignatureRule.For(help));
  }

  [Fact]
  public void StatusOf_AnAddedGroup_IsNew()
  {
    // Given
    PlanItemRef logging = PlanItemRef.ForPackageGroup(ItemId.Parse("logging"));
    PlanEntry group = PlanEntry.For(logging, PlanEntryChange.Added, Fields((PlanFields.Name, "Logging"), (PlanFields.Description, null)));
    PlanEntry serilog = PlanEntry.For(PlanItemRef.ForPackageMembership("Serilog"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, "logging")));
    PlannedSystem planned = OverlayMerge.Build(ShopWithPackages("Serilog"), PlanWith(group, serilog));

    // When
    PlanStatusSet status = planned.StatusOf(logging);

    // Then
    Assert.Equal(new[] { PlanStatus.New }, status.Statuses);
    Assert.Null(status.Problem);
  }

  [Fact]
  public void StatusOf_ARegionANodeIsPlacedIn_IsModifiedAndTheNodeIsnt()
  {
    // Given
    PlanEntry moved = PlanEntry.For(PlanItemRef.ForRegionPlacement(RegionPlans.Orders), PlanEntryChange.Changed, Fields((PlanFields.RegionId, "ui")));

    // When
    PlannedSystem planned = OverlayMerge.Build(RegionPlans.Shop(), PlanWith(moved));

    // Then
    Assert.Equal(new[] { PlanStatus.Modified }, planned.StatusOf(PlanItemRef.ForRegion(RegionPlans.UiId)).Statuses);
    Assert.Equal(new[] { PlanStatus.Modified }, planned.StatusOf(PlanItemRef.ForRegion(RegionPlans.DomainId)).Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, planned.StatusOf(PlanItemRef.ForRegion(RegionPlans.RingId)).Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, planned.StatusOf(PlanItemRef.ForComponent(ItemId.Parse("orders"))).Statuses);
  }

  [Fact]
  public void StatusOf_BothRegions_AreModifiedWhenOneGoesInTheOthersMiddle()
  {
    // Given
    PlanEntry surrounds = PlanEntry.For(PlanItemRef.ForRegion(RegionPlans.RingId), PlanEntryChange.Changed, Fields((PlanFields.Middle, "ui")));

    // When
    PlannedSystem planned = OverlayMerge.Build(RegionPlans.Shop(), PlanWith(surrounds));

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal(new[] { PlanStatus.Modified }, planned.StatusOf(PlanItemRef.ForRegion(RegionPlans.RingId)).Statuses);
    Assert.Equal(new[] { PlanStatus.Modified }, planned.StatusOf(PlanItemRef.ForRegion(RegionPlans.UiId)).Statuses);
  }

  [Fact]
  public void ChangedPlaces_LeavesOutASubRegionThatWasOnlyReordered()
  {
    // Given
    PlanEntry reordered = PlanEntry.For(PlanItemRef.ForRegion(RegionPlans.SecondId), PlanEntryChange.Changed, Fields(("arrangement.place.system", "0.5")));

    // When
    PlannedSystem planned = OverlayMerge.Build(RegionPlans.Shop(), PlanWith(reordered));

    // Then
    Assert.Equal(0.5, Assert.Single(planned.Shown.RegionWithId(RegionPlans.SecondId).Arrangements).Place);
    Assert.Empty(planned.ChangedPlaces);
    Assert.Empty(planned.ChangeTree());
    Assert.Equal(new[] { PlanStatus.Unchanged }, planned.StatusOf(PlanItemRef.ForRegion(RegionPlans.SecondId)).Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, planned.StatusOf(PlanItemRef.ForRegion(RegionPlans.DomainId)).Statuses);
  }
}
