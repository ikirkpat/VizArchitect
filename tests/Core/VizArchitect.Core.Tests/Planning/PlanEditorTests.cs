using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.Planning.OverlayMergeTests;

namespace VizArchitect.Core.Tests.Planning;

public class PlanEditorTests
{
  private static readonly PlanItemRef Billing = PlanItemRef.ForComponent(ItemId.Parse("billing"));
  private static readonly PlanItemRef Shipping = PlanItemRef.ForComponent(ItemId.Parse("shipping"));

  private static readonly PlanItemRef MovedHelper = PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Helper);

  [Fact]
  public void FollowMoveLinks_WritesAnAddedLinkEntryTaggedWithTheMovedItem()
  {
    // Given
    Integration needed = CodeMoveSystems.SavedReference(CodeMoveSystems.PayUnit, CodeMoveSystems.DomainUnit) with { IsFromCode = true };

    // When
    IReadOnlyList<PlanEntry> entries = PlanEditor.FollowMoveLinks(Array.Empty<PlanEntry>(), MovedHelper, new[] { needed }, Array.Empty<Integration>());

    // Then
    PlanEntry entry = Assert.Single(entries);
    Assert.Equal((PlanItemRef.ForLink(needed), PlanEntryChange.Added), (entry.Item, entry.Change));
    Assert.Equal(("Type", "orders", "web", "T:Web.Helper"), FollowsOf(entry));
  }

  [Fact]
  public void FollowMoveLinks_WritesARemovedLinkEntryTaggedWithTheMovedItem()
  {
    // Given
    Integration unused = CodeMoveSystems.SavedReference(CodeMoveSystems.PayUnit, CodeMoveSystems.WebUnit);

    // When
    IReadOnlyList<PlanEntry> entries = PlanEditor.FollowMoveLinks(Array.Empty<PlanEntry>(), MovedHelper, Array.Empty<Integration>(), new[] { unused });

    // Then
    PlanEntry entry = Assert.Single(entries);
    Assert.Equal((PlanItemRef.ForLink(unused), PlanEntryChange.Removed), (entry.Item, entry.Change));
    Assert.Equal(("Type", "orders", "web", "T:Web.Helper"), FollowsOf(entry));
  }

  [Fact]
  public void Fold_AMoveBackToItsActualPlace_DropsItsTaggedLinkEntries()
  {
    // Given
    SoftwareSystem actual = CodeMoveSystems.Shop();
    PlanEntry moved = PlanEntry.For(
      MovedHelper,
      PlanEntryChange.Changed,
      Fields((PlanFields.Parent, null), (PlanFields.OwnerBuildUnitId, "domain")));
    Integration needed = CodeMoveSystems.SavedReference(CodeMoveSystems.PayUnit, CodeMoveSystems.DomainUnit) with { IsFromCode = true };
    IReadOnlyList<PlanEntry> before = PlanEditor.FollowMoveLinks(new[] { moved }, MovedHelper, new[] { needed }, Array.Empty<Integration>());
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(before.ToArray()));
    CodeNode helper = actual.CodeNodeOf(CodeMoveSystems.WebOwner, CodeMoveSystems.Helper)!;
    PlanEdit back = new PlanEdit(
      PlanEditKind.Edit,
      PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.DomainOwner, CodeMoveSystems.Helper),
      Fields(
        (PlanFields.Id, helper.Key.Value),
        (PlanFields.Name, helper.Name),
        (PlanFields.Description, helper.Description),
        (PlanFields.KindLabel, helper.KindLabel),
        (PlanFields.Parent, CodeMoveSystems.WebNamespace.Value),
        (PlanFields.OwnerComponentId, "orders"),
        (PlanFields.OwnerBuildUnitId, "web"),
        (PlanFields.OwnerPackage, null)));

    // When
    IReadOnlyList<PlanEntry> entries = PlanEditor.Fold(before, back, actual, planned);

    // Then
    Assert.Empty(entries);
  }

  [Fact]
  public void TaggedWith_IsTrueForTheItemOrSomethingInsideIt()
  {
    // Given
    Integration needed = CodeMoveSystems.SavedReference(CodeMoveSystems.PayUnit, CodeMoveSystems.DomainUnit) with { IsFromCode = true };
    PlanEntry entry = Assert.Single(PlanEditor.FollowMoveLinks(Array.Empty<PlanEntry>(), MovedHelper, new[] { needed }, Array.Empty<Integration>()));
    PlanItemRef web = PlanItemRef.ForBuildUnit(CodeMoveSystems.OrdersId, CodeMoveSystems.WebId);
    PlanItemRef page = PlanItemRef.ForCode(ItemKind.Type, CodeMoveSystems.WebOwner, CodeMoveSystems.Page);

    // When
    bool[] tagged = { PlanEditor.TaggedWith(entry, MovedHelper), PlanEditor.TaggedWith(entry, web), PlanEditor.TaggedWith(entry, page) };

    // Then
    Assert.Equal(new[] { true, true, false }, tagged);
  }

  private static (string?, string?, string?, string?) FollowsOf(PlanEntry entry)
  {
    return (
      entry.Fields[PlanFields.FollowsKind],
      entry.Fields[PlanFields.FollowsComponentId],
      entry.Fields[PlanFields.FollowsBuildUnitId],
      entry.Fields[PlanFields.FollowsKey]);
  }

  [Fact]
  public void Fold_AddWithNoEntry_MakesAdded()
  {
    // Given
    PlanEdit edit = new PlanEdit(PlanEditKind.Add, Shipping, Fields((PlanFields.Name, "Shipping"), (PlanFields.Description, null)));

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnShop(edit);

    // Then
    PlanEntry entry = Assert.Single(entries);
    Assert.IsType<ComponentEntry>(entry);
    Assert.Equal(Shipping, entry.Item);
    Assert.Equal(PlanEntryChange.Added, entry.Change);
    Assert.Equal("Shipping", entry.Fields[PlanFields.Name]);
  }

  [Fact]
  public void Fold_EditOfAnAddedItem_StaysAdded()
  {
    // Given
    PlanEntry added = Added(Shipping, (PlanFields.Name, "Shipping"));
    PlanEdit edit = new PlanEdit(PlanEditKind.Edit, Shipping, Fields((PlanFields.Id, "delivery"), (PlanFields.Name, "Delivery"), (PlanFields.Description, null)));

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnShop(edit, added);

    // Then
    PlanEntry entry = Assert.Single(entries);
    Assert.Equal(PlanEntryChange.Added, entry.Change);
    Assert.Equal(PlanItemRef.ForComponent(ItemId.Parse("delivery")), entry.Item);
    Assert.Equal("Delivery", entry.Fields[PlanFields.Name]);
    Assert.False(entry.Fields.ContainsKey(PlanFields.Id));
  }

  [Fact]
  public void Fold_RemoveOfAnAddedItem_DropsItAndItsInsideEntries()
  {
    // Given
    PlanEntry added = Added(Shipping, (PlanFields.Name, "Shipping"));
    PlanEntry addedInside = Added(PlanItemRef.ForBuildUnit(ItemId.Parse("shipping"), ItemId.Parse("api")), (PlanFields.Name, "Api"));
    PlanEdit edit = new PlanEdit(PlanEditKind.Remove, Shipping, Fields());

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnShop(edit, added, addedInside);

    // Then
    Assert.Empty(entries);
  }

  [Fact]
  public void Fold_EditOfAnExistingItem_MakesChangedWithOnlyTheDifferingFields()
  {
    // Given
    PlanEdit edit = new PlanEdit(PlanEditKind.Edit, Billing, Fields((PlanFields.Id, "billing"), (PlanFields.Name, "Payments"), (PlanFields.Description, "Takes money")));

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnShop(edit);

    // Then
    PlanEntry entry = Assert.Single(entries);
    Assert.Equal(PlanEntryChange.Changed, entry.Change);
    Assert.Equal(Billing, entry.Item);
    Assert.Equal(new[] { PlanFields.Name }, entry.Fields.Keys);
    Assert.Equal("Payments", entry.Fields[PlanFields.Name]);
  }

  [Fact]
  public void Fold_EditClearingADetailTheCodeDoesNotHave_DropsTheEntry()
  {
    // Given
    SoftwareSystem actual = FollowPlans.Shop();
    string parametersField = PlanFields.DetailPrefix + "parameters";
    PlanEntry changed = PlanEntry.For(FollowPlans.LoadPlace, PlanEntryChange.Changed, Fields((parametersField, "int id")));
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(changed));
    PlanEdit edit = new PlanEdit(PlanEditKind.Edit, FollowPlans.LoadPlace, Fields((PlanFields.Name, "Load()"), (parametersField, null)));

    // When
    IReadOnlyList<PlanEntry> entries = PlanEditor.Fold(new[] { changed }, edit, actual, planned);

    // Then
    Assert.Empty(entries);
  }

  [Fact]
  public void Fold_EditBackToTheActualValues_DropsTheEntry()
  {
    // Given
    PlanEntry changed = PlanEntry.For(Billing, PlanEntryChange.Changed, Fields((PlanFields.Name, "Payments")));
    PlanEdit edit = new PlanEdit(PlanEditKind.Edit, Billing, Fields((PlanFields.Id, "billing"), (PlanFields.Name, "Billing"), (PlanFields.Description, "Takes money")));

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnShop(edit, changed);

    // Then
    Assert.Empty(entries);
  }

  [Fact]
  public void Fold_RemoveOfAChangedItem_MakesRemoved()
  {
    // Given
    PlanEntry changed = PlanEntry.For(Billing, PlanEntryChange.Changed, Fields((PlanFields.Id, "payments")));
    PlanEdit edit = new PlanEdit(PlanEditKind.Remove, PlanItemRef.ForComponent(ItemId.Parse("payments")), Fields());

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnShop(edit, changed);

    // Then
    PlanEntry entry = Assert.Single(entries);
    Assert.Equal(PlanEntryChange.Removed, entry.Change);
    Assert.Equal(Billing, entry.Item);
  }

  [Fact]
  public void Fold_RenameOfAParent_RekeysEntriesInsideIt()
  {
    // Given
    PlanEntry added = Added(Shipping, (PlanFields.Name, "Shipping"));
    PlanEntry addedInside = Added(PlanItemRef.ForBuildUnit(ItemId.Parse("shipping"), ItemId.Parse("api")), (PlanFields.Name, "Api"));
    PlanEdit edit = new PlanEdit(PlanEditKind.Edit, Shipping, Fields((PlanFields.Id, "delivery"), (PlanFields.Name, "Shipping"), (PlanFields.Description, null)));

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnShop(edit, added, addedInside);

    // Then
    Assert.Contains(entries, entry => entry.Item == PlanItemRef.ForComponent(ItemId.Parse("delivery")));
    Assert.Contains(entries, entry => entry.Item == PlanItemRef.ForBuildUnit(ItemId.Parse("delivery"), ItemId.Parse("api")));
    Assert.Equal(2, entries.Count);
  }

  [Fact]
  public void Fold_EditOfARemovedItem_Throws()
  {
    // Given
    PlanEntry removed = PlanEntry.For(Billing, PlanEntryChange.Removed, Fields());
    PlanEdit edit = new PlanEdit(PlanEditKind.Edit, Billing, Fields((PlanFields.Name, "Payments")));

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => FoldOnShop(edit, removed));

    // Then
    Assert.Equal(PlanEditor.RemovedItemReason, exception.Message);
  }

  [Fact]
  public void Fold_EditOfAnAddedCodeItemWithANewKey_RekeysItAndTheItemsInsideIt()
  {
    // Given
    CodeOwner core = CodeOwner.ForBuildUnit(ItemId.Parse("billing"), ItemId.Parse("core"));
    PlanItemRef invoice = PlanItemRef.ForCode(ItemKind.Type, core, CodeKey.Parse("T:Invoice"));
    PlanItemRef pay = PlanItemRef.ForCode(ItemKind.Member, core, CodeKey.Parse("M:Invoice.Pay"));
    PlanEntry addedType = Added(invoice, (PlanFields.Name, "Invoice"), (PlanFields.KindLabel, "«class»"), (PlanFields.Parent, null));
    PlanEntry addedMember = Added(pay, (PlanFields.Name, "Pay"), (PlanFields.KindLabel, "«method»"), (PlanFields.Parent, "T:Invoice"));
    PlanEdit edit = new PlanEdit(PlanEditKind.Edit, invoice, Fields((PlanFields.Id, "T:Bill"), (PlanFields.Name, "Bill"), (PlanFields.KindLabel, "«class»"), (PlanFields.Parent, null)));

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnShop(edit, addedType, addedMember);

    // Then
    PlanEntry type = Assert.Single(entries, entry => entry.Item.Kind == ItemKind.Type);
    PlanEntry member = Assert.Single(entries, entry => entry.Item.Kind == ItemKind.Member);
    Assert.Equal(CodeKey.Parse("T:Bill"), type.Item.CodeKey);
    Assert.Equal("T:Bill", member.Fields[PlanFields.Parent]);
  }

  [Fact]
  public void Fold_RemoveOfAnAddedCodeItem_DropsTheItemsInsideIt()
  {
    // Given
    CodeOwner core = CodeOwner.ForBuildUnit(ItemId.Parse("billing"), ItemId.Parse("core"));
    PlanItemRef invoice = PlanItemRef.ForCode(ItemKind.Type, core, CodeKey.Parse("T:Invoice"));
    PlanItemRef line = PlanItemRef.ForCode(ItemKind.Type, core, CodeKey.Parse("T:Invoice.Line"));
    PlanItemRef total = PlanItemRef.ForCode(ItemKind.Member, core, CodeKey.Parse("P:Invoice.Line.Total"));
    PlanEntry addedType = Added(invoice, (PlanFields.Name, "Invoice"), (PlanFields.Parent, null));
    PlanEntry addedNested = Added(line, (PlanFields.Name, "Line"), (PlanFields.Parent, "T:Invoice"));
    PlanEntry addedMember = Added(total, (PlanFields.Name, "Total"), (PlanFields.Parent, "T:Invoice.Line"));
    PlanEdit edit = new PlanEdit(PlanEditKind.Remove, invoice, Fields());

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnShop(edit, addedType, addedNested, addedMember);

    // Then
    Assert.Empty(entries);
  }

  [Fact]
  public void Fold_MoveOfAnAddedBuildUnit_RekeysItToTheNewComponent()
  {
    // Given
    PlanItemRef api = PlanItemRef.ForBuildUnit(ItemId.Parse("billing"), ItemId.Parse("api"));
    PlanEntry added = Added(api, (PlanFields.Name, "Api"));
    PlanEdit edit = new PlanEdit(PlanEditKind.Edit, api, Fields((PlanFields.Id, "api"), (PlanFields.Name, "Api"), (PlanFields.ComponentId, "orders")));

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnShop(edit, added);

    // Then
    PlanEntry entry = Assert.Single(entries);
    Assert.Equal(PlanEntryChange.Added, entry.Change);
    Assert.Equal(PlanItemRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api")), entry.Item);
  }

  [Fact]
  public void Fold_AddFlowStep_MakesAFlowStepEntry()
  {
    // Given
    PlanItemRef step = PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "p1");
    IReadOnlyDictionary<string, string?> fields = FlowStepEntry.FieldsFor(FlowNodeKind.Exit, null, "throw", null, new FlowStepPlace(null, 0, "0"));
    PlanEdit edit = new PlanEdit(PlanEditKind.Add, step, fields);

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnFlowShop(edit);

    // Then
    PlanEntry entry = Assert.Single(entries);
    Assert.IsType<FlowStepEntry>(entry);
    Assert.Equal(step, entry.Item);
    Assert.Equal(PlanEntryChange.Added, entry.Change);
    Assert.Equal("throw", entry.Fields[PlanFields.Text]);
  }

  [Fact]
  public void Fold_FirstUseOfAMember_AlsoAddsACallsLinkEntry()
  {
    // Given
    PlanItemRef step = PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "p1");
    IReadOnlyDictionary<string, string?> fields = FlowStepEntry.FieldsFor(FlowNodeKind.MemberUse, FlowPlans.Load, null, null, new FlowStepPlace(null, 0, "0"));
    PlanEdit edit = new PlanEdit(PlanEditKind.Add, step, fields);

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnFlowShop(edit);

    // Then
    PlanEntry link = Assert.Single(entries, entry => entry is LinkEntry);
    Assert.Equal(PlanItemRef.ForLink(FlowPlans.Calls(FlowPlans.Run, FlowPlans.Load)), link.Item);
    Assert.Equal(PlanEntryChange.Added, link.Change);
  }

  [Fact]
  public void Fold_RemoveLastUse_AlsoAddsARemovedCallsLinkEntry()
  {
    // Given
    PlanEdit edit = new PlanEdit(PlanEditKind.Remove, PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "0"), Fields());

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnFlowShop(edit);

    // Then
    PlanEntry link = Assert.Single(entries, entry => entry is LinkEntry);
    Assert.Equal(PlanItemRef.ForLink(FlowPlans.Calls(FlowPlans.Run, FlowPlans.Save)), link.Item);
    Assert.Equal(PlanEntryChange.Removed, link.Change);
  }

  [Fact]
  public void Fold_SecondUse_AddsNoLinkEntry()
  {
    // Given
    PlanItemRef step = PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "p1");
    IReadOnlyDictionary<string, string?> fields = FlowStepEntry.FieldsFor(FlowNodeKind.MemberUse, FlowPlans.Save, null, null, new FlowStepPlace(null, 0, "0"));
    PlanEdit edit = new PlanEdit(PlanEditKind.Add, step, fields);

    // When
    IReadOnlyList<PlanEntry> entries = FoldOnFlowShop(edit);

    // Then
    PlanEntry entry = Assert.Single(entries);
    Assert.IsType<FlowStepEntry>(entry);
  }

  private static IReadOnlyList<PlanEntry> FoldOnFlowShop(PlanEdit edit, params PlanEntry[] entries)
  {
    SoftwareSystem actual = FlowPlans.Shop();
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(entries));
    return PlanEditor.Fold(entries, edit, actual, planned);
  }

  private static IReadOnlyList<PlanEntry> FoldOnShop(PlanEdit edit, params PlanEntry[] entries)
  {
    SoftwareSystem actual = Shop();
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(entries));
    return PlanEditor.Fold(entries, edit, actual, planned);
  }

  private static PlanEntry Added(PlanItemRef item, params (string Name, string? Value)[] fields)
  {
    return PlanEntry.For(item, PlanEntryChange.Added, Fields(fields));
  }

  [Fact]
  public void Fold_AddPackageGroup_GivesAGroupEntryAndOneMembershipEntryPerName()
  {
    // Given
    SoftwareSystem actual = ShopWithPackages("Serilog", "NLog");
    PlanItemRef logging = PlanItemRef.ForPackageGroup(ItemId.Parse("logging"));
    PlanEdit addGroup = new PlanEdit(PlanEditKind.Add, logging, Fields((PlanFields.Name, "Logging"), (PlanFields.Description, null)));
    IReadOnlyList<PlanEntry> entries = Array.Empty<PlanEntry>();

    // When
    entries = PlanEditor.Fold(entries, addGroup, actual, OverlayMerge.Build(actual, PlanWith(entries.ToArray())));
    foreach (string name in new[] { "Serilog", "NLog" })
    {
      PlanEdit join = new PlanEdit(PlanEditKind.Edit, PlanItemRef.ForPackageMembership(name), Fields((PlanFields.GroupId, "logging")));
      entries = PlanEditor.Fold(entries, join, actual, OverlayMerge.Build(actual, PlanWith(entries.ToArray())));
    }

    // Then
    Assert.Equal(3, entries.Count);
    PackageGroupEntry group = Assert.IsType<PackageGroupEntry>(entries[0]);
    Assert.Equal(PlanEntryChange.Added, group.Change);
    Assert.Equal(logging, group.Item);
    IEnumerable<PackageMembershipEntry> memberships = entries.Skip(1).Select(entry => Assert.IsType<PackageMembershipEntry>(entry));
    Assert.Equal(new[] { "Serilog", "NLog" }, memberships.Select(entry => entry.Item.PackageName));
    Assert.All(memberships, entry => Assert.Equal("logging", entry.Fields[PlanFields.GroupId]));
  }

  [Fact]
  public void Revert_ASubRegion_KeepsItsNewPlace()
  {
    // Given
    SoftwareSystem actual = RegionPlans.Shop();
    PlanItemRef second = PlanItemRef.ForRegion(RegionPlans.SecondId);
    PlanEntry changed = PlanEntry.For(second, PlanEntryChange.Changed, Fields((PlanFields.Name, "Last"), ("arrangement.place.system", "0.5"), ("arrangement.share.system", "0.7")));
    Plan plan = PlanWith(changed);

    // When
    IReadOnlyList<PlanEntry> kept = PlanEditor.Revert(plan.Entries, second, OverlayMerge.Build(actual, plan));

    // Then
    PlanEntry entry = Assert.Single(kept);
    Assert.Equal(second, entry.Item);
    Assert.Equal(new[] { ("arrangement.place.system", (string?)"0.5") }, entry.Fields.Select(field => (field.Key, field.Value)));
  }

  [Fact]
  public void EditRegion_WithANewId_CarriesItsPlacementEntries()
  {
    // Given
    SoftwareSystem actual = RegionPlans.Shop();
    PlanItemRef added = PlanItemRef.ForRegion(ItemId.Parse("ports"));
    PlanItemRef saved = PlanItemRef.ForRegion(RegionPlans.UiId);
    PlanEntry[] entries =
    {
      Added(added, (PlanFields.Name, "Ports"), (PlanFields.Color, "#A8DDB5")),
      PlanEntry.For(PlanItemRef.ForRegionPlacement(RegionPlans.Billing), PlanEntryChange.Changed, Fields((PlanFields.RegionId, "ports"))),
      PlanEntry.For(PlanItemRef.ForRegionPlacement(RegionPlans.Orders), PlanEntryChange.Changed, Fields((PlanFields.RegionId, "ui"))),
    };
    PlanEdit renamesAdded = new PlanEdit(PlanEditKind.Edit, added, Fields((PlanFields.Id, "adapters"), (PlanFields.Name, "Ports"), (PlanFields.Color, "#A8DDB5")));
    PlanEdit renamesSaved = new PlanEdit(PlanEditKind.Edit, saved, Fields((PlanFields.Id, "screens"), (PlanFields.Name, "Ui")));

    // When
    IReadOnlyList<PlanEntry> once = PlanEditor.Fold(entries, renamesAdded, actual, OverlayMerge.Build(actual, PlanWith(entries)));
    IReadOnlyList<PlanEntry> twice = PlanEditor.Fold(once, renamesSaved, actual, OverlayMerge.Build(actual, PlanWith(once.ToArray())));
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(twice.ToArray()));

    // Then
    Assert.Empty(planned.Flags);
    Assert.Equal(new[] { RegionPlans.Billing }, planned.Shown.RegionWithId(ItemId.Parse("adapters")).Nodes);
    Assert.Equal(new[] { RegionPlans.Orders }, planned.Shown.RegionWithId(ItemId.Parse("screens")).Nodes);
  }
}
