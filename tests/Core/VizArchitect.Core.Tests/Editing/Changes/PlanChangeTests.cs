using VizArchitect.CodePort;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Core.Tests.Planning;
using VizArchitect.Core.Tests.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class PlanChangeTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly IReadOnlyList<string> NoLinks = Array.Empty<string>();
  private static readonly IReadOnlyDictionary<string, string?> NoFields = new Dictionary<string, string?>();
  private static readonly ItemId Billing = ItemId.Parse("billing");
  private static readonly ItemId Shipping = ItemId.Parse("shipping");
  private static readonly PlanEntry BillingRenamed = PlanEntry.For(PlanItemRef.ForComponent(Billing), PlanEntryChange.Changed, NameFields("Bills"));
  private static readonly PlanEntry ShippingAdded = PlanEntry.For(PlanItemRef.ForComponent(Shipping), PlanEntryChange.Added, NameFields("Shipping"));
  private static readonly PlanEntry ShippingApiAdded = PlanEntry.For(PlanItemRef.ForBuildUnit(Shipping, ItemId.Parse("api")), PlanEntryChange.Added, NameFields("Api"));

  [Fact]
  public void StartPlanChange_AddsThePlan_AndWritesItsFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    FakeClock clock = FakeClock.AtTen();
    StartPlanChange change = new StartPlanChange(PlanId, "Add payments", null, NoLinks, clock);

    // When
    change.ApplyTo(system);

    // Then
    Plan plan = Assert.Single(system.Plans);
    Assert.Equal(clock.Now, plan.CreatedAt);
    Assert.Equal(new[] { ItemRef.ForPlan(PlanPlace.InPlansFolderFor(PlanId)) }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }

  [Fact]
  public void EditPlanChange_FileNamedAfterTheOldId_IsRenamed()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    FakeClock clock = FakeClock.AtTen();
    system.AddPlan(PlanId, "Add payments", null, NoLinks, clock.Now);
    ItemId newId = ItemId.Parse("card-payments");
    EditPlanChange change = new EditPlanChange(PlanPlace.InPlansFolderFor(PlanId), newId, "Card payments", null, NoLinks, clock);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(newId, system.Plans[0].Id);
    Assert.Equal(new[] { ItemRef.ForPlan(PlanPlace.InPlansFolderFor(newId)) }, change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForPlan(PlanPlace.InPlansFolderFor(PlanId)) }, change.FilesToDelete);
  }

  [Fact]
  public void EditPlanChange_FileNamedSomethingElse_KeepsItsName()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    FakeClock clock = FakeClock.AtTen();
    PlanPlace place = PlanPlace.InPlansFolder("payments-draft.vap");
    system.AddPlan(PlanId, "Add payments", null, NoLinks, clock.Now, place);
    ItemId newId = ItemId.Parse("card-payments");
    EditPlanChange change = new EditPlanChange(place, newId, "Card payments", null, NoLinks, clock);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(place, system.Plans[0].Place);
    Assert.Equal(new[] { ItemRef.ForPlan(place) }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }

  [Fact]
  public void DeletePlanChange_DeletesItsFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, NoLinks, FakeClock.AtTen().Now);
    DeletePlanChange change = new DeletePlanChange(PlanPlace.InPlansFolderFor(PlanId));

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(system.Plans);
    Assert.Empty(change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForPlan(PlanPlace.InPlansFolderFor(PlanId)) }, change.FilesToDelete);
  }

  [Fact]
  public void SetPlanEntryChange_FoldsTheEditAndWritesThePlanFile()
  {
    // Given
    SoftwareSystem system = ShopWithPlan(FakeClock.AtTen());
    PlanEdit edit = new PlanEdit(PlanEditKind.Add, PlanItemRef.ForComponent(ItemId.Parse("shipping")), NameFields("Shipping"));
    SetPlanEntryChange change = new SetPlanEntryChange(PlanPlace.InPlansFolderFor(PlanId), edit, FakeClock.AtTen());

    // When
    change.ApplyTo(system);

    // Then
    PlanEntry entry = Assert.Single(system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
    Assert.Equal(PlanEntryChange.Added, entry.Change);
    Assert.DoesNotContain(system.Components, component => component.Id == ItemId.Parse("shipping"));
    Assert.Equal(new[] { ItemRef.ForPlan(PlanPlace.InPlansFolderFor(PlanId)) }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }

  [Fact]
  public void SetPlanEntryChange_WhenTheMergedEntryWouldBeFlagged_ThrowsAndChangesNothing()
  {
    // Given
    SoftwareSystem system = ShopWithPlan(FakeClock.AtTen());
    PlanEdit edit = new PlanEdit(PlanEditKind.Add, PlanItemRef.ForComponent(ItemId.Parse("shipping")), NameFields("Billing"));
    SetPlanEntryChange change = new SetPlanEntryChange(PlanPlace.InPlansFolderFor(PlanId), edit, FakeClock.AtTen());

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => change.ApplyTo(system));

    // Then
    Assert.Contains("Billing", exception.Message);
    Assert.Empty(system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
  }

  [Fact]
  public void SetPlanEntryChange_UpdatesThePlansUpdatedAt()
  {
    // Given
    FakeClock clock = FakeClock.AtTen();
    SoftwareSystem system = ShopWithPlan(clock);
    clock.Advance(TimeSpan.FromHours(1));
    PlanEdit edit = new PlanEdit(PlanEditKind.Remove, PlanItemRef.ForComponent(ItemId.Parse("billing")), new Dictionary<string, string?>());
    SetPlanEntryChange change = new SetPlanEntryChange(PlanPlace.InPlansFolderFor(PlanId), edit, clock);

    // When
    change.ApplyTo(system);

    // Then
    Plan plan = system.PlanAt(PlanPlace.InPlansFolderFor(PlanId));
    Assert.Equal(clock.Now, plan.UpdatedAt);
    Assert.NotEqual(plan.CreatedAt, plan.UpdatedAt);
  }

  [Fact]
  public void RevertPlanItemChange_DropsTheItemsEntry()
  {
    // Given
    SoftwareSystem system = ShopWithEntries(BillingRenamed, ShippingAdded);
    RevertPlanItemChange change = new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), PlanItemRef.ForComponent(Billing), FakeClock.AtTen());

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { ShippingAdded }, system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
    Assert.Equal(new[] { ItemRef.ForPlan(PlanPlace.InPlansFolderFor(PlanId)) }, change.FilesToWrite);
  }

  [Fact]
  public void RevertPlanItemChange_ABoxWithChangesInside_DropsThemAll()
  {
    // Given
    SoftwareSystem system = ShopWithEntries(BillingRenamed, ShippingAdded, ShippingApiAdded);
    RevertPlanItemChange change = new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), PlanItemRef.ForComponent(Shipping), FakeClock.AtTen());

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { BillingRenamed }, system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
  }

  [Fact]
  public void RevertPlanItemChange_TheSystem_EmptiesThePlan()
  {
    // Given
    SoftwareSystem system = ShopWithEntries(BillingRenamed, ShippingAdded, ShippingApiAdded);
    RevertPlanItemChange change = new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), PlanItemRef.ForSystem(system.Id), FakeClock.AtTen());

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
  }

  [Fact]
  public void RevertPlanItemChange_OfATypesRemoval_BringsBackTheLinksAndStepsIntoIt()
  {
    // Given
    FakeClock clock = FakeClock.AtTen();
    SoftwareSystem system = FollowPlans.Shop();
    system.AddPlan(PlanId, "Add payments", null, NoLinks, clock.Now);
    PlanEntry removesStore = PlanEntry.For(FollowPlans.Store, PlanEntryChange.Removed, NoFields);
    system.SetPlanEntries(PlanPlace.InPlansFolderFor(PlanId), new[] { removesStore }, clock.Now);
    PlanItemRef runCallsLoad = PlanItemRef.ForLink(FollowPlans.RunCallsLoad());
    PlannedSystem before = OverlayMerge.Build(system, system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)));
    RevertPlanItemChange change = new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), FollowPlans.Store, clock);

    // When
    change.ApplyTo(system);

    // Then
    Plan plan = system.PlanAt(PlanPlace.InPlansFolderFor(PlanId));
    PlannedSystem after = OverlayMerge.Build(system, plan);
    Assert.Equal(new[] { PlanStatus.Removed }, before.StatusOf(runCallsLoad).Statuses);
    Assert.Equal(new[] { PlanStatus.Removed }, before.StatusOf(FollowPlans.UsesLoadStep).Statuses);
    Assert.Empty(plan.Entries);
    Assert.Equal(new[] { PlanStatus.Unchanged }, after.StatusOf(runCallsLoad).Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, after.StatusOf(FollowPlans.UsesLoadStep).Statuses);
  }

  [Fact]
  public void RevertPlanItemChange_OfAMembersSignatureChange_DropsTheMarks()
  {
    // Given
    FakeClock clock = FakeClock.AtTen();
    SoftwareSystem system = FollowPlans.Shop();
    system.AddPlan(PlanId, "Add payments", null, NoLinks, clock.Now);
    Dictionary<string, string?> parameters = new Dictionary<string, string?> { [PlanFields.DetailPrefix + FakeCodePlanningHelp.ParametersField] = "int id" };
    PlanEntry reSignsLoad = PlanEntry.For(FollowPlans.LoadPlace, PlanEntryChange.Changed, parameters);
    system.SetPlanEntries(PlanPlace.InPlansFolderFor(PlanId), new[] { reSignsLoad }, clock.Now);
    SignatureRule signature = SignatureRule.For(new PlanningHelpFinder(new ICodePlanningHelp[] { new FakeCodePlanningHelp() }));
    PlanItemRef runCallsLoad = PlanItemRef.ForLink(FollowPlans.RunCallsLoad());
    PlannedSystem before = OverlayMerge.Build(system, system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)), signature);
    RevertPlanItemChange change = new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), FollowPlans.LoadPlace, clock);

    // When
    change.ApplyTo(system);

    // Then
    PlannedSystem after = OverlayMerge.Build(system, system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)), signature);
    Assert.True(before.StatusOf(runCallsLoad).Has(PlanStatus.Modified));
    Assert.Equal(new[] { PlanStatus.Unchanged }, after.StatusOf(runCallsLoad).Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, after.StatusOf(FollowPlans.RunPlace).Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, after.StatusOf(FollowPlans.UsesLoadStep).Statuses);
  }

  [Fact]
  public void RevertPlanItemChange_NothingToRevert_Throws()
  {
    // Given
    SoftwareSystem system = ShopWithEntries(ShippingAdded);
    RevertPlanItemChange change = new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), PlanItemRef.ForComponent(Billing), FakeClock.AtTen());

    // When
    Action revert = () => change.ApplyTo(system);

    // Then
    Assert.Throws<DomainRuleException>(revert);
    Assert.Equal(new[] { ShippingAdded }, system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
  }

  [Fact]
  public void Revert_Step_DropsTheCallsLinkEntryItAdded()
  {
    // Given
    PlanEntry step = AddedStep("p1", FlowStepEntry.FieldsFor(FlowNodeKind.MemberUse, FlowPlans.Load, null, null, new FlowStepPlace(null, 0, "0")));
    PlanEntry link = PlanEntry.For(PlanItemRef.ForLink(FlowPlans.Calls(FlowPlans.Run, FlowPlans.Load)), PlanEntryChange.Added, NoFields);
    SoftwareSystem system = FlowShopWithEntries(step, link);
    RevertPlanItemChange change = new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), step.Item, FakeClock.AtTen());

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
  }

  [Fact]
  public void Revert_Step_DropsStepsPlacedAfterIt()
  {
    // Given
    PlanEntry first = AddedStep("p1", FlowStepEntry.FieldsFor(FlowNodeKind.Exit, null, "throw", null, new FlowStepPlace(null, 0, "0")));
    PlanEntry second = AddedStep("p2", FlowStepEntry.FieldsFor(FlowNodeKind.Exit, null, "return", null, new FlowStepPlace(null, 0, "p1")));
    PlanEntry other = AddedStep("p3", FlowStepEntry.FieldsFor(FlowNodeKind.Exit, null, "break", null, new FlowStepPlace(null, 0, "1")));
    SoftwareSystem system = FlowShopWithEntries(first, second, other);
    RevertPlanItemChange change = new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), first.Item, FakeClock.AtTen());

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { other }, system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
  }

  [Fact]
  public void Revert_CallsLinkEntry_KeepsTheStep()
  {
    // Given
    PlanEntry step = AddedStep("p1", FlowStepEntry.FieldsFor(FlowNodeKind.MemberUse, FlowPlans.Load, null, null, new FlowStepPlace(null, 0, "0")));
    PlanEntry link = PlanEntry.For(PlanItemRef.ForLink(FlowPlans.Calls(FlowPlans.Run, FlowPlans.Load)), PlanEntryChange.Added, NoFields);
    SoftwareSystem system = FlowShopWithEntries(step, link);
    RevertPlanItemChange change = new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), link.Item, FakeClock.AtTen());

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { step }, system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
  }

  private static PlanEntry AddedStep(string key, IReadOnlyDictionary<string, string?> fields)
  {
    return PlanEntry.For(PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, key), PlanEntryChange.Added, fields);
  }

  private static SoftwareSystem FlowShopWithEntries(params PlanEntry[] entries)
  {
    FakeClock clock = FakeClock.AtTen();
    SoftwareSystem system = FlowPlans.Shop();
    system.AddPlan(PlanId, "Add payments", null, NoLinks, clock.Now);
    system.SetPlanEntries(PlanPlace.InPlansFolderFor(PlanId), entries, clock.Now);
    return system;
  }

  [Fact]
  public void RevertPlanItem_AMovedCodeItem_DropsTheLinkEntriesTaggedWithItOrInsideIt()
  {
    // Given
    PlanItemRef helper = PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Helper);
    PlanEntry moved = PlanEntry.For(helper, PlanEntryChange.Changed, OverlayMergeTests.Fields((PlanFields.Parent, null), (PlanFields.OwnerBuildUnitId, "domain")));
    Integration needed = CodeMoveSystems.SavedReference(CodeMoveSystems.PayUnit, CodeMoveSystems.DomainUnit) with { IsFromCode = true };
    IReadOnlyList<PlanEntry> entries = PlanEditor.FollowMoveLinks(new[] { moved }, helper, new[] { needed }, Array.Empty<Integration>());
    FakeClock clock = FakeClock.AtTen();
    SoftwareSystem system = CodeMoveSystems.Shop();
    system.AddPlan(PlanId, "Move code", null, NoLinks, clock.Now);
    system.SetPlanEntries(PlanPlace.InPlansFolderFor(PlanId), entries, clock.Now);
    PlanItemRef shownHelper = PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.DomainOwner, CodeMoveSystems.Helper);
    RevertPlanItemChange change = new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), shownHelper, clock);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(system.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
  }

  private static SoftwareSystem ShopWithEntries(params PlanEntry[] entries)
  {
    FakeClock clock = FakeClock.AtTen();
    SoftwareSystem system = ShopWithPlan(clock);
    system.SetPlanEntries(PlanPlace.InPlansFolderFor(PlanId), entries, clock.Now);
    return system;
  }

  private static SoftwareSystem ShopWithPlan(FakeClock clock)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(ItemId.Parse("billing"), "Billing", null);
    system.AddPlan(PlanId, "Add payments", null, NoLinks, clock.Now);
    return system;
  }

  private static IReadOnlyDictionary<string, string?> NameFields(string name)
  {
    return new Dictionary<string, string?> { [PlanFields.Name] = name, [PlanFields.Description] = null };
  }
}
