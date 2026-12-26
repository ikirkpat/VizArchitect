using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning;

public class OverlayMergeTests
{
  private static readonly ItemId Billing = ItemId.Parse("billing");
  private static readonly ItemId Orders = ItemId.Parse("orders");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(Orders, ItemId.Parse("api"));

  [Fact]
  public void Build_AnAddedComponent_IsInTheShownSystem()
  {
    // Given
    SoftwareSystem actual = Shop();
    PlanEntry added = PlanEntry.For(PlanItemRef.ForComponent(ItemId.Parse("shipping")), PlanEntryChange.Added, Fields((PlanFields.Name, "Shipping")));

    // When
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(added));

    // Then
    Assert.Contains(planned.Shown.Components, component => component.Name == "Shipping");
    Assert.DoesNotContain(actual.Components, component => component.Name == "Shipping");
    Assert.Empty(planned.Flags);
  }

  [Fact]
  public void Build_ARemovedComponent_StaysInTheShownSystemMarkedRemoved()
  {
    // Given
    SoftwareSystem actual = Shop();
    PlanEntry removed = PlanEntry.For(PlanItemRef.ForComponent(Orders), PlanEntryChange.Removed, Fields());

    // When
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(removed));

    // Then
    Assert.Contains(planned.Shown.Components, component => component.Id == Orders);
    Assert.True(planned.Shown.IsRemoved(PlanItemRef.ForComponent(Orders)));
    Assert.False(actual.IsRemoved(PlanItemRef.ForComponent(Orders)));
  }

  [Fact]
  public void Build_AChangedComponent_HasItsNewNameAndId()
  {
    // Given
    SoftwareSystem actual = Shop();
    PlanEntry changed = PlanEntry.For(
      PlanItemRef.ForComponent(Billing),
      PlanEntryChange.Changed,
      Fields((PlanFields.Id, "payments"), (PlanFields.Name, "Payments")));

    // When
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(changed));

    // Then
    Component payments = Assert.Single(planned.Shown.Components, component => component.Id == ItemId.Parse("payments"));
    Assert.Equal("Payments", payments.Name);
    Assert.Equal("Takes money", payments.Description);
    Assert.Equal(PlanItemRef.ForComponent(ItemId.Parse("payments")), planned.ShownPlaceOf(PlanItemRef.ForComponent(Billing)));
    Assert.Equal(PlanItemRef.ForComponent(Billing), planned.ActualPlaceOf(PlanItemRef.ForComponent(ItemId.Parse("payments"))));
  }

  [Fact]
  public void Build_AppliesChangesThenRemovalsThenAdditionsParentsFirst()
  {
    // Given
    SoftwareSystem actual = Shop();
    ItemId payments = ItemId.Parse("payments");
    PlanEntry addedInside = PlanEntry.For(PlanItemRef.ForBuildUnit(Billing, ItemId.Parse("api")), PlanEntryChange.Added, Fields((PlanFields.Name, "Api")));
    PlanEntry removedInside = PlanEntry.For(PlanItemRef.ForBuildUnit(Billing, ItemId.Parse("core")), PlanEntryChange.Removed, Fields());
    PlanEntry renamedParent = PlanEntry.For(PlanItemRef.ForComponent(Billing), PlanEntryChange.Changed, Fields((PlanFields.Id, "payments")));

    // When
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(addedInside, removedInside, renamedParent));

    // Then
    Assert.Empty(planned.Flags);
    Component parent = Assert.Single(planned.Shown.Components, component => component.Id == payments);
    Assert.Equal(new[] { "core", "api" }, parent.BuildUnits.Select(buildUnit => buildUnit.Id.Value));
    Assert.True(planned.Shown.IsRemoved(PlanItemRef.ForBuildUnit(payments, ItemId.Parse("core"))));
  }

  [Fact]
  public void Build_AnEntryARuleRefuses_IsFlaggedWithCoresReason()
  {
    // Given
    SoftwareSystem actual = Shop();
    PlanEntry clash = PlanEntry.For(PlanItemRef.ForComponent(ItemId.Parse("shipping")), PlanEntryChange.Added, Fields((PlanFields.Name, "Orders")));
    PlanEntry gone = PlanEntry.For(PlanItemRef.ForComponent(ItemId.Parse("gone")), PlanEntryChange.Removed, Fields());

    // When
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(clash, gone));

    // Then
    Assert.Equal(2, planned.Flags.Count);
    Assert.Contains(planned.Flags, flag => flag.Entry == clash && flag.Reason.Contains("Orders"));
    Assert.Contains(planned.Flags, flag => flag.Entry == gone && flag.Reason.Contains("gone"));
    Assert.DoesNotContain(planned.Shown.Components, component => component.Id == ItemId.Parse("shipping"));
  }

  [Fact]
  public void Build_AnAddedTypeWithMembers_IsInTheShownSystem()
  {
    // Given
    CodeKey invoice = CodeKey.Parse("T:Shop.Orders.Invoice");
    CodeKey pay = CodeKey.Parse("M:Shop.Orders.Invoice.Pay(System.Int32)");
    PlanEntry addedType = PlanEntry.For(
      PlanItemRef.ForCode(ItemKind.Type, Api, invoice),
      PlanEntryChange.Added,
      Fields((PlanFields.Name, "Invoice"), (PlanFields.KindLabel, "«class»"), (PlanFields.Parent, "N:Shop.Orders")));
    PlanEntry addedMember = PlanEntry.For(
      PlanItemRef.ForCode(ItemKind.Member, Api, pay),
      PlanEntryChange.Added,
      Fields((PlanFields.Name, "Pay"), (PlanFields.KindLabel, "«method»"), (PlanFields.Parent, invoice.Value), (PlanFields.DetailPrefix + "parameters", "int amount")));

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMaps.CodeMapBuilderTests.SystemWithApiCode(), PlanWith(addedMember, addedType));

    // Then
    Assert.Empty(planned.Flags);
    CodeNode type = planned.Shown.CodeNodeOf(Api, invoice)!;
    CodeNode member = planned.Shown.CodeNodeOf(Api, pay)!;
    Assert.Equal(CodeKey.Parse("N:Shop.Orders"), type.NamespaceParent);
    Assert.Equal("«class»", type.KindLabel);
    Assert.Equal(invoice, member.NamespaceParent);
    Assert.Equal("int amount", member.Details["parameters"]);
  }

  [Fact]
  public void Build_AMovedType_IsUnderItsNewNamespace()
  {
    // Given
    CodeKey order = CodeKey.Parse("T:Shop.Orders.Order");
    PlanEntry moved = PlanEntry.For(PlanItemRef.ForCode(ItemKind.Type, Api, order), PlanEntryChange.Changed, Fields((PlanFields.Parent, "N:Shop")));

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMaps.CodeMapBuilderTests.SystemWithApiCode(), PlanWith(moved));

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal(CodeKey.Parse("N:Shop"), planned.Shown.CodeNodeOf(Api, order)!.NamespaceParent);
  }

  [Fact]
  public void Build_AnAddedCodeLink_IsShown()
  {
    // Given
    Integration calls = SaveCallsRun();
    PlanEntry added = PlanEntry.For(PlanItemRef.ForLink(calls), PlanEntryChange.Added, Fields());

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMaps.CodeMapBuilderTests.SystemWithApiCode(), PlanWith(added));

    // Then
    Assert.Empty(planned.Flags);
    Assert.Contains(planned.Shown.AllLinks(), link => link.IsSameLinkAs(calls));
  }

  [Fact]
  public void Build_ARemovedFoundInCodeLink_IsMarkedRemoved()
  {
    // Given
    Integration calls = SaveCallsRun();
    PlanEntry removed = PlanEntry.For(PlanItemRef.ForLink(calls), PlanEntryChange.Removed, Fields());

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMaps.CodeMapBuilderTests.SystemWithApiCode(calls), PlanWith(removed));

    // Then
    Assert.Empty(planned.Flags);
    Assert.True(planned.Shown.IsRemoved(PlanItemRef.ForLink(calls)));
    Assert.Contains(planned.Shown.AllLinks(), link => link.IsSameLinkAs(calls));
  }

  [Fact]
  public void Build_AnAddedPackage_IsShown()
  {
    // Given
    PlanEntry added = PlanEntry.For(PlanItemRef.ForPackage("stripe.net@45.0.0"), PlanEntryChange.Added, Fields((PlanFields.Name, "Stripe.net"), (PlanFields.Version, "45.0.0")));

    // When
    PlannedSystem planned = OverlayMerge.Build(Shop(), PlanWith(added));

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal("Stripe.net", Assert.Single(planned.Shown.ExternalPackages).Name);
  }

  [Fact]
  public void Build_AChangedEntryWhoseItemIsGone_IsFlagged()
  {
    // Given
    PlanEntry renamed = PlanEntry.For(PlanItemRef.ForComponent(ItemId.Parse("shipping")), PlanEntryChange.Changed, Fields((PlanFields.Name, "Delivery")));

    // When
    PlannedSystem planned = OverlayMerge.Build(Shop(), PlanWith(renamed));

    // Then
    PlanFlag flag = Assert.Single(planned.Flags);
    Assert.Same(renamed, flag.Entry);
    Assert.Contains("shipping", flag.Reason);
  }

  [Fact]
  public void Build_AnAddedTypeTheCodeNowHas_IsFlaggedAlreadyInCode()
  {
    // Given
    CodeKey order = CodeKey.Parse("T:Shop.Orders.Order");
    PlanEntry added = PlanEntry.For(
      PlanItemRef.ForCode(ItemKind.Type, Api, order),
      PlanEntryChange.Added,
      Fields((PlanFields.Name, "Order"), (PlanFields.KindLabel, "«class»"), (PlanFields.Parent, "N:Shop.Orders")));

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMaps.CodeMapBuilderTests.SystemWithApiCode(), PlanWith(added));

    // Then
    PlanFlag flag = Assert.Single(planned.Flags);
    Assert.Equal(OverlayMerge.AlreadyInCodeReason, flag.Reason);
  }

  [Fact]
  public void HasNodeNamedLike_MatchesFolderParent()
  {
    // Given
    CodeKey orderKey = CodeKey.Parse("T:Planned.Order");
    PlanItemRef order = PlanItemRef.ForCode(ItemKind.Type, Api, orderKey);
    IReadOnlyDictionary<string, string?> fields = Fields((PlanFields.Name, "Order"), (PlanFields.KindLabel, "«class»"), (PlanFields.Parent, "file:Orders/Order.cs"));
    PlanEntry added = PlanEntry.For(order, PlanEntryChange.Added, fields);

    SoftwareSystem actual = CodeMaps.CodeMapBuilderTests.SystemWithApiCode();
    Plan plan = PlanWith(added);

    // When
    PlannedSystem planned = OverlayMerge.Build(actual, plan);

    // Then
    PlanFlag flag = Assert.Single(planned.Flags);
    Assert.Equal(OverlayMerge.AlreadyInCodeReason, flag.Reason);
  }

  [Fact]
  public void Build_AnAddedMemberTheCodeHasUnderAnotherKey_IsFlaggedAlreadyInCode()
  {
    // Given
    PlanEntry added = PlanEntry.For(
      PlanItemRef.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Orders.Order.Save(Planned)")),
      PlanEntryChange.Added,
      Fields((PlanFields.Name, "Save()"), (PlanFields.KindLabel, "«method»"), (PlanFields.Parent, "T:Shop.Orders.Order")));

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMaps.CodeMapBuilderTests.SystemWithApiCode(), PlanWith(added));

    // Then
    PlanFlag flag = Assert.Single(planned.Flags);
    Assert.Equal(OverlayMerge.AlreadyInCodeReason, flag.Reason);
  }

  [Fact]
  public void Build_AnAddedMemberNamedLikeOneInAnotherType_IsInTheShownSystem()
  {
    // Given
    CodeKey save = CodeKey.Parse("M:Shop.Root.Save");
    PlanEntry added = PlanEntry.For(
      PlanItemRef.ForCode(ItemKind.Member, Api, save),
      PlanEntryChange.Added,
      Fields((PlanFields.Name, "Save()"), (PlanFields.KindLabel, "«method»"), (PlanFields.Parent, "T:Shop.Root")));

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMaps.CodeMapBuilderTests.SystemWithApiCode(), PlanWith(added));

    // Then
    Assert.Empty(planned.Flags);
    Assert.NotNull(planned.Shown.CodeNodeOf(Api, save));
  }

  [Fact]
  public void Build_AnAddedBuildUnitWhoseCodePathIsTaken_IsFlaggedAlreadyInCode()
  {
    // Given
    SoftwareSystem actual = Shop();
    actual.EditBuildUnit(Billing, ItemId.Parse("core"), ItemId.Parse("core"), "Core", null, CodePath.Parse("src/Billing"), null);
    PlanEntry added = PlanEntry.For(
      PlanItemRef.ForBuildUnit(Orders, ItemId.Parse("api")),
      PlanEntryChange.Added,
      Fields((PlanFields.Name, "Api"), (PlanFields.CodePath, "src/Billing")));

    // When
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(added));

    // Then
    PlanFlag flag = Assert.Single(planned.Flags);
    Assert.Equal(OverlayMerge.AlreadyInCodeReason, flag.Reason);
  }

  [Fact]
  public void Build_AFlaggedEntry_IsLeftOutOfTheShownSystem()
  {
    // Given
    SoftwareSystem actual = Shop();
    actual.EditBuildUnit(Billing, ItemId.Parse("core"), ItemId.Parse("core"), "Core", null, CodePath.Parse("src/Billing"), null);
    PlanEntry added = PlanEntry.For(
      PlanItemRef.ForBuildUnit(Orders, ItemId.Parse("api")),
      PlanEntryChange.Added,
      Fields((PlanFields.Name, "Api"), (PlanFields.CodePath, "src/Billing")));

    // When
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(added));

    // Then
    Assert.Empty(planned.Shown.Components.Single(component => component.Id == Orders).BuildUnits);
  }

  private static Integration SaveCallsRun()
  {
    LinkEnd save = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));
    LinkEnd run = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Root.Run"));
    return new Integration(save, IntegrationCatalog.ReferenceId, run, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
  }

  [Fact]
  public void Build_FlowStepEntry_ShowsTheStepAdded()
  {
    // Given
    PlanItemRef step = PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "p1");
    PlanEntry added = PlanEntry.For(step, PlanEntryChange.Added, FlowStepEntry.FieldsFor(FlowNodeKind.Exit, null, "throw", null, new FlowStepPlace(null, 0, "0")));

    // When
    PlannedSystem planned = OverlayMerge.Build(FlowPlans.Shop(), PlanWith(added));

    // Then
    MethodFlow flow = planned.Shown.FlowOf(FlowPlans.Api, FlowPlans.RunKey)!;
    Assert.Equal(new[] { "0", "p1", "1" }, flow.Steps.Select(flowStep => flowStep.Key));
    Assert.Equal(new[] { PlanStatus.New }, planned.StatusOf(step).Statuses);
  }

  [Fact]
  public void Build_AfterStepGone_FlagsTheEntry()
  {
    // Given
    PlanItemRef step = PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "p1");
    PlanEntry added = PlanEntry.For(step, PlanEntryChange.Added, FlowStepEntry.FieldsFor(FlowNodeKind.Exit, null, "throw", null, new FlowStepPlace(null, 0, "7")));

    // When
    PlannedSystem planned = OverlayMerge.Build(FlowPlans.Shop(), PlanWith(added));

    // Then
    PlanFlag flag = Assert.Single(planned.Flags);
    Assert.Equal(string.Format(SoftwareSystem.NoSuchFlowStepReasonFormat, "7"), flag.Reason);
  }

  [Fact]
  public void Build_MethodWithStepChanges_IsModifiedAndItsTypeIsModified()
  {
    // Given
    PlanItemRef step = PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "1");
    PlanEntry changed = PlanEntry.For(step, PlanEntryChange.Changed, Fields((PlanFields.Text, "throw")));

    // When
    PlannedSystem planned = OverlayMerge.Build(FlowPlans.Shop(), PlanWith(changed));

    // Then
    Assert.Equal(new[] { PlanStatus.Modified }, planned.StatusOf(step).Statuses);
    Assert.Equal(new[] { PlanStatus.Modified }, planned.StatusOf(PlanItemRef.ForCode(ItemKind.Member, FlowPlans.Api, FlowPlans.RunKey)).Statuses);
    Assert.Equal(new[] { PlanStatus.Modified }, planned.StatusOf(PlanItemRef.ForCode(ItemKind.Type, FlowPlans.Api, FlowPlans.ServiceKey)).Statuses);
  }

  [Fact]
  public void Build_CallsLinkEntry_ShowsThePlannedCallsLink()
  {
    // Given
    Integration calls = FlowPlans.Calls(FlowPlans.Run, FlowPlans.Load);
    PlanEntry added = PlanEntry.For(PlanItemRef.ForLink(calls), PlanEntryChange.Added, Fields());

    // When
    PlannedSystem planned = OverlayMerge.Build(FlowPlans.Shop(), PlanWith(added));

    // Then
    Assert.Contains(planned.Shown.AllLinks(), link => link.IsSameLinkAs(calls));
    Assert.Empty(planned.Flags);
  }

  [Fact]
  public void Build_StepMovedAfterAStepThePlanAdds_IsNotFlagged()
  {
    // Given
    PlanItemRef added = PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "p1");
    PlanEntry add = PlanEntry.For(added, PlanEntryChange.Added, FlowStepEntry.FieldsFor(FlowNodeKind.Exit, null, "throw", null, new FlowStepPlace(null, 0, "1")));
    PlanItemRef moved = PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "0");
    PlanEntry move = PlanEntry.For(moved, PlanEntryChange.Changed, Fields((PlanFields.After, "p1")));

    // When
    PlannedSystem planned = OverlayMerge.Build(FlowPlans.Shop(), PlanWith(add, move));

    // Then
    Assert.Empty(planned.Flags);
    MethodFlow flow = planned.Shown.FlowOf(FlowPlans.Api, FlowPlans.RunKey)!;
    Assert.Equal(new[] { "1", "p1", "0" }, flow.Steps.Select(flowStep => flowStep.Key));
  }

  internal static SoftwareSystem Shop()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(Billing, "Billing", "Takes money");
    system.AddComponent(Orders, "Orders", null);
    system.AddBuildUnit(Billing, ItemId.Parse("core"), "Core", null, null);
    return system;
  }

  [Fact]
  public void Build_ACodeNodeEntryWithOwnerFields_ShowsTheItemInItsNewOwner()
  {
    // Given
    PlanEntry moved = MovesHelperToDomainsTop();

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(moved));

    // Then
    Assert.NotNull(planned.Shown.CodeNodeOf(CodeMoveSystems.DomainOwner, CodeMoveSystems.Helper));
    Assert.Null(planned.Shown.CodeNodeOf(CodeMoveSystems.WebOwner, CodeMoveSystems.Helper));
    Assert.Empty(planned.Flags);
  }

  [Fact]
  public void Build_ALaterEntryOnSomethingInsideTheMovedItem_FindsItInItsNewPlace()
  {
    // Given
    PlanItemRef format = PlanItemRef.ForCode(ItemKind.Member, CodeMoveSystems.WebOwner, CodeMoveSystems.Format);
    PlanEntry described = PlanEntry.For(format, PlanEntryChange.Changed, Fields((PlanFields.Description, "Formats")));

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(MovesHelperToDomainsTop(), described));

    // Then
    Assert.Equal("Formats", planned.Shown.CodeNodeOf(CodeMoveSystems.DomainOwner, CodeMoveSystems.Format)!.Description);
    Assert.Empty(planned.Flags);
  }

  [Fact]
  public void Build_AFlowStepEntryUsingAMovedMember_FindsIt()
  {
    // Given
    PlanItemRef order = PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.DomainOwner, CodeMoveSystems.Order);
    PlanEntry moved = PlanEntry.For(
      order,
      PlanEntryChange.Changed,
      Fields((PlanFields.Parent, null), (PlanFields.OwnerPackage, "json@1.0.0")));
    LinkEnd place = LinkEnd.ForCode(ItemKind.Member, CodeMoveSystems.DomainOwner, CodeMoveSystems.Place);
    PlanItemRef step = PlanItemRef.ForFlowStep(CodeMoveSystems.WebOwner, CodeMoveSystems.Show, "planned-1");
    IReadOnlyDictionary<string, string?> stepFields = FlowStepEntry.FieldsFor(FlowNodeKind.MemberUse, place, null, null, new FlowStepPlace(null, 0, null));
    PlanEntry added = PlanEntry.For(step, PlanEntryChange.Added, stepFields);

    // When
    PlannedSystem planned = OverlayMerge.Build(CodeMoveSystems.Shop(), PlanWith(moved, added));

    // Then
    LinkEnd movedPlace = LinkEnd.ForCode(ItemKind.Member, CodeMoveSystems.JsonOwner, CodeMoveSystems.Place);
    Assert.Equal(movedPlace, planned.Shown.FlowStepOf(CodeMoveSystems.WebOwner, CodeMoveSystems.Show, "planned-1")!.Uses);
    Assert.Empty(planned.Flags);
  }

  // Moves Web's helper to the top of Domain.
  private static PlanEntry MovesHelperToDomainsTop()
  {
    PlanItemRef helper = PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Helper);
    return PlanEntry.For(
      helper,
      PlanEntryChange.Changed,
      Fields((PlanFields.Parent, null), (PlanFields.OwnerComponentId, "orders"), (PlanFields.OwnerBuildUnitId, "domain")));
  }

  internal static Plan PlanWith(params PlanEntry[] entries)
  {
    DateTimeOffset now = DateTimeOffset.UnixEpoch;
    return new Plan(ItemId.Parse("plan"), "Plan", null, Array.Empty<string>(), now, now, entries);
  }

  internal static IReadOnlyDictionary<string, string?> Fields(params (string Name, string? Value)[] fields)
  {
    return fields.ToDictionary(field => field.Name, field => field.Value);
  }

  [Fact]
  public void Build_WithAnAddedGroupAndMemberships_ShowsTheGroupWithItsPackages()
  {
    // Given
    PlanItemRef logging = PlanItemRef.ForPackageGroup(ItemId.Parse("logging"));
    PlanEntry group = PlanEntry.For(logging, PlanEntryChange.Added, Fields((PlanFields.Name, "Logging"), (PlanFields.Description, null)));
    PlanEntry serilog = PlanEntry.For(PlanItemRef.ForPackageMembership("Serilog"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, "logging")));
    PlanEntry nlog = PlanEntry.For(PlanItemRef.ForPackageMembership("NLog"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, "logging")));

    // When
    PlannedSystem planned = OverlayMerge.Build(ShopWithPackages("Serilog", "NLog"), PlanWith(serilog, nlog, group));

    // Then
    Assert.Empty(planned.Flags);
    PackageGroup shown = Assert.Single(planned.Shown.PackageGroups);
    Assert.Equal("Logging", shown.Name);
    Assert.Equal(new[] { "Serilog", "NLog" }, shown.PackageNames);
  }

  [Fact]
  public void Build_AMembershipEntryForAGroupThatIsGone_IsFlagged()
  {
    // Given
    PlanEntry joins = PlanEntry.For(PlanItemRef.ForPackageMembership("Serilog"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, "logging")));

    // When
    PlannedSystem planned = OverlayMerge.Build(ShopWithPackages("Serilog"), PlanWith(joins));

    // Then
    PlanFlag flag = Assert.Single(planned.Flags);
    Assert.Same(joins, flag.Entry);
    Assert.Contains("logging", flag.Reason);
  }

  [Fact]
  public void Build_ARemovedGroup_StaysDrawnRemovedWithItsPackages()
  {
    // Given
    SoftwareSystem actual = ShopWithPackages("Serilog");
    actual.AddPackageGroup(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }, null);
    PlanItemRef group = PlanItemRef.ForPackageGroup(ItemId.Parse("logging"));
    PlanEntry removes = PlanEntry.For(group, PlanEntryChange.Removed, Fields());

    // When
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(removes));

    // Then
    Assert.Empty(planned.Flags);
    Assert.True(planned.Shown.IsRemoved(group));
    Assert.Equal(ItemId.Parse("logging"), planned.Shown.GroupOfPackage("Serilog")!.Id);
    Assert.Equal(new[] { PlanStatus.Removed }, planned.StatusOf(group).Statuses);
  }

  internal static SoftwareSystem ShopWithPackages(params string[] names)
  {
    SoftwareSystem system = Shop();
    system.SetExternalPackages(names.Select(name => new ExternalPackage(name, "1.0.0", false, Array.Empty<CodeNode>())));
    return system;
  }

  [Fact]
  public void Merge_AddsRegionsBeforeTheirPlacements()
  {
    // Given
    PlanEntry placed = PlanEntry.For(PlanItemRef.ForRegionPlacement(RegionPlans.Billing), PlanEntryChange.Changed, Fields((PlanFields.RegionId, "ports")));
    PlanEntry nested = PlanEntry.For(PlanItemRef.ForRegion(ItemId.Parse("ports")), PlanEntryChange.Added, Fields((PlanFields.Name, "Ports"), (PlanFields.Color, "#A8DDB5"), (PlanFields.Parent, "outside")));
    PlanEntry around = PlanEntry.For(PlanItemRef.ForRegion(ItemId.Parse("outside")), PlanEntryChange.Added, Fields((PlanFields.Name, "Outside"), (PlanFields.Color, "#A8DDB5")));

    // When
    PlannedSystem planned = OverlayMerge.Build(RegionPlans.Shop(), PlanWith(placed, nested, around));

    // Then
    Assert.Empty(planned.Flags);
    Region ports = planned.Shown.RegionWithId(ItemId.Parse("ports"));
    Assert.Equal(new[] { RegionPlans.Billing }, ports.Nodes);
    Assert.Equal(ItemId.Parse("outside"), ports.ParentId);
  }

  [Fact]
  public void Merge_AChangeToARegionOrNodeThatsGone_IsFlaggedAndLeftOut()
  {
    // Given
    PlanEntry goneRegion = PlanEntry.For(PlanItemRef.ForRegion(ItemId.Parse("gone")), PlanEntryChange.Changed, Fields((PlanFields.Name, "Gone")));
    PlanEntry goneParent = PlanEntry.For(PlanItemRef.ForRegion(RegionPlans.UiId), PlanEntryChange.Changed, Fields((PlanFields.Parent, "gone")));
    PlanEntry goneNode = PlanEntry.For(PlanItemRef.ForRegionPlacement(PlacedNode.ForComponent(ItemId.Parse("gone"))), PlanEntryChange.Changed, Fields((PlanFields.RegionId, "ui")));
    PlanEntry fits = PlanEntry.For(PlanItemRef.ForRegionPlacement(RegionPlans.Orders), PlanEntryChange.Changed, Fields((PlanFields.RegionId, "ui")));

    // When
    PlannedSystem planned = OverlayMerge.Build(RegionPlans.Shop(), PlanWith(goneRegion, goneParent, goneNode, fits));

    // Then
    Assert.Equal(new[] { goneRegion, goneParent, goneNode }, planned.Flags.Select(flag => flag.Entry));
    Assert.All(planned.Flags, flag => Assert.Contains("gone", flag.Reason));
    Region ui = planned.Shown.RegionWithId(RegionPlans.UiId);
    Assert.Null(ui.ParentId);
    Assert.Equal(new[] { RegionPlans.Orders }, ui.Nodes);
  }
}
