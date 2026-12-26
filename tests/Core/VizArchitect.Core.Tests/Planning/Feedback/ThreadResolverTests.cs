using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning.Feedback;

public class ThreadResolverTests
{
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly CodeOwner BillingCore = CodeOwner.ForBuildUnit(BillingId, CoreId);
  private static readonly LinkEnd Charge = LinkEnd.ForCode(ItemKind.Member, BillingCore, CodeKey.Parse("M:Billing.Payments.Charge"));
  private static readonly PlanItemRef Orders = PlanItemRef.ForComponent(FlowPlans.OrdersId);
  private static readonly PlanItemRef Billing = PlanItemRef.ForComponent(BillingId);
  private static readonly ItemId LoggingId = ItemId.Parse("logging");
  private static readonly string SerilogKey = ExternalPackage.KeyOf("Serilog", "1.0.0");

  [Fact]
  public void FoundTargets_SystemLevelItems_FoundById()
  {
    // Given
    NoteTarget component = NoteTarget.ForItem(Billing);
    NoteTarget buildUnit = NoteTarget.ForItem(PlanItemRef.ForBuildUnit(BillingId, CoreId));
    NoteTarget externalSystem = NoteTarget.ForItem(PlanItemRef.ForExternalSystem(ItemId.Parse("stripe")));
    NoteTarget group = NoteTarget.ForItem(PlanItemRef.ForPackageGroup(LoggingId));
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    IReadOnlyList<NoteTarget> found = resolver.FoundTargets(ThreadOn(component, buildUnit, externalSystem, group));

    // Then
    Assert.Equal(new[] { component, buildUnit, externalSystem, group }, found);
  }

  [Fact]
  public void FoundTargets_CodeBoxAndPackage_FoundByOwnerAndKey()
  {
    // Given
    NoteTarget type = NoteTarget.ForItem(PlanItemRef.ForCode(ItemKind.Type, FlowPlans.Api, FlowPlans.ServiceKey));
    NoteTarget package = NoteTarget.ForItem(PlanItemRef.ForPackage(SerilogKey));
    NoteTarget missing = NoteTarget.ForItem(PlanItemRef.ForCode(ItemKind.Type, FlowPlans.Api, CodeKey.Parse("T:Shop.Gone")));
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    IReadOnlyList<NoteTarget> found = resolver.FoundTargets(ThreadOn(type, package, missing));

    // Then
    Assert.Equal(new[] { type, package }, found);
  }

  [Fact]
  public void FoundTargets_FlowStep_FoundInItsMembersPlannedFlow()
  {
    // Given
    NoteTarget exit = NoteTarget.ForItem(PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "1"));
    NoteTarget missing = NoteTarget.ForItem(PlanItemRef.ForFlowStep(FlowPlans.Api, FlowPlans.RunKey, "9"));
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    IReadOnlyList<NoteTarget> found = resolver.FoundTargets(ThreadOn(exit, missing));

    // Then
    Assert.Equal(new[] { exit }, found);
  }

  [Fact]
  public void FoundTargets_Line_FoundWhenBothEndsAndALinkRollUpToThePattern()
  {
    // Given
    NoteTarget line = NoteTarget.ForLine(new NoteLine(Orders, Billing, IntegrationCatalog.ReferencesCodeInId));
    NoteTarget calls = NoteTarget.ForLine(new NoteLine(PlanItemRef.ForEnd(FlowPlans.Run), PlanItemRef.ForEnd(Charge), IntegrationCatalog.CallsId));
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    IReadOnlyList<NoteTarget> found = resolver.FoundTargets(ThreadOn(line, calls));

    // Then
    Assert.Equal(new[] { line, calls }, found);
  }

  [Fact]
  public void FoundTargets_Line_NotFoundWhenNothingLeftBetweenTheEnds()
  {
    // Given
    NoteTarget line = NoteTarget.ForLine(new NoteLine(Orders, Billing, IntegrationCatalog.ReferencesCodeInId));
    ThreadResolver resolver = ResolverFor(Shop(hasCallIntoBilling: false));

    // When
    IReadOnlyList<NoteTarget> found = resolver.FoundTargets(ThreadOn(line));

    // Then
    Assert.Empty(found);
  }

  [Fact]
  public void FoundTargets_Line_NotFoundForAnotherPattern()
  {
    // Given
    NoteTarget line = NoteTarget.ForLine(new NoteLine(Orders, Billing, IntegrationCatalog.PackageReferenceId));
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    IReadOnlyList<NoteTarget> found = resolver.FoundTargets(ThreadOn(line));

    // Then
    Assert.Empty(found);
  }

  [Fact]
  public void FoundTargets_MovedItem_NotFoundUnderItsOldName()
  {
    // Given
    PlanEntry renamed = PlanEntry.For(Billing, PlanEntryChange.Changed, Fields((PlanFields.Id, "payments"), (PlanFields.Name, "Payments")));
    PlannedSystem planned = OverlayMerge.Build(Shop(), OverlayMergeTests.PlanWith(renamed));
    ThreadResolver resolver = ResolverFor(planned.Shown);

    // When
    IReadOnlyList<NoteTarget> found = resolver.FoundTargets(ThreadOn(NoteTarget.ForItem(Billing)));

    // Then
    Assert.Empty(found);
  }

  [Fact]
  public void FoundTargets_MovedBack_FoundAgain()
  {
    // Given
    PlanEntry renamed = PlanEntry.For(Billing, PlanEntryChange.Changed, Fields((PlanFields.Id, "payments"), (PlanFields.Name, "Payments")));
    PlanEntry renamedBack = PlanEntry.For(Billing, PlanEntryChange.Changed, Fields((PlanFields.Id, "billing"), (PlanFields.Name, "Billing")));
    PlannedSystem moved = OverlayMerge.Build(Shop(), OverlayMergeTests.PlanWith(renamed));
    PlannedSystem movedBack = OverlayMerge.Build(Shop(), OverlayMergeTests.PlanWith(renamedBack));
    NoteThread thread = ThreadOn(NoteTarget.ForItem(Billing));

    // When
    IReadOnlyList<NoteTarget> whileMoved = ResolverFor(moved.Shown).FoundTargets(thread);
    IReadOnlyList<NoteTarget> afterMovingBack = ResolverFor(movedBack.Shown).FoundTargets(thread);

    // Then
    Assert.Empty(whileMoved);
    Assert.Single(afterMovingBack);
  }

  [Fact]
  public void FoundTargets_RemovedItemStillDrawn_IsFound()
  {
    // Given
    PlanEntry removed = PlanEntry.For(Billing, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(Shop(), OverlayMergeTests.PlanWith(removed));
    ThreadResolver resolver = ResolverFor(planned.Shown);

    // When
    IReadOnlyList<NoteTarget> found = resolver.FoundTargets(ThreadOn(NoteTarget.ForItem(Billing)));

    // Then
    Assert.Equal(new[] { NoteTarget.ForItem(Billing) }, found);
  }

  [Fact]
  public void Resolve_SomeTargetsFound_KeepsOnlyThose()
  {
    // Given
    NoteTarget billing = NoteTarget.ForItem(Billing);
    NoteTarget gone = NoteTarget.ForItem(PlanItemRef.ForComponent(ItemId.Parse("shipping")));
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    IReadOnlyList<NoteThread> resolved = resolver.Resolve(new[] { ThreadOn(billing, gone) });

    // Then
    NoteThread thread = Assert.Single(resolved);
    Assert.Equal(new[] { billing }, thread.Place.Targets);
  }

  [Fact]
  public void Resolve_NoneFound_LeavesThreadOut()
  {
    // Given
    NoteTarget gone = NoteTarget.ForItem(PlanItemRef.ForComponent(ItemId.Parse("shipping")));
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    IReadOnlyList<NoteThread> resolved = resolver.Resolve(new[] { ThreadOn(gone) });

    // Then
    Assert.Empty(resolved);
  }

  [Fact]
  public void Resolve_InsideThread_FoundWhenItsScopeIs()
  {
    // Given
    NoteThread insideBilling = ThreadAt(ThreadPlace.InsideOf(Billing));
    NoteThread insideShipping = ThreadAt(ThreadPlace.InsideOf(PlanItemRef.ForComponent(ItemId.Parse("shipping"))));
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    IReadOnlyList<NoteThread> resolved = resolver.Resolve(new[] { insideBilling, insideShipping });

    // Then
    Assert.Equal(new[] { insideBilling }, resolved);
  }

  [Fact]
  public void Resolve_InsideWorld_AlwaysFound()
  {
    // Given
    NoteThread insideWorld = ThreadAt(ThreadPlace.InsideWorld());
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    IReadOnlyList<NoteThread> resolved = resolver.Resolve(new[] { insideWorld });

    // Then
    Assert.Equal(new[] { insideWorld }, resolved);
  }

  // FlowPlans' shop, plus component Billing (build unit Core with Payments.Charge, which Run calls
  // unless told not to), external system Stripe, and package Serilog in group Logging.
  [Fact]
  public void Normalized_CodeNodeNamedWithAnotherKind_TakesItsKindFromTheCode()
  {
    // Given
    PlanItemRef chargeAsType = PlanItemRef.ForCode(ItemKind.Type, BillingCore, Charge.CodeKey!);
    NoteLine line = new NoteLine(Orders, chargeAsType, null);
    ThreadPlace place = ThreadPlace.OnItems(new[] { NoteTarget.ForItem(chargeAsType), NoteTarget.ForLine(line) });
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    ThreadPlace normalized = resolver.Normalized(place);

    // Then
    PlanItemRef charge = PlanItemRef.ForEnd(Charge);
    Assert.Equal(NoteTarget.ForItem(charge), normalized.Targets[0]);
    Assert.Equal(charge, normalized.Targets[1].Line!.To);
    Assert.Equal(Orders, normalized.Targets[1].Line!.From);
  }

  [Fact]
  public void Normalized_InsideACodeNode_TakesItsKindFromTheCode()
  {
    // Given
    PlanItemRef chargeAsType = PlanItemRef.ForCode(ItemKind.Type, BillingCore, Charge.CodeKey!);
    ThreadResolver resolver = ResolverFor(Shop());

    // When
    ThreadPlace normalized = resolver.Normalized(ThreadPlace.InsideOf(chargeAsType));

    // Then
    Assert.Equal(PlanItemRef.ForEnd(Charge), normalized.Inside);
  }

  internal static SoftwareSystem Shop(bool hasCallIntoBilling = true)
  {
    SoftwareSystem system = FlowPlans.Shop();
    system.AddComponent(BillingId, "Billing", null);
    system.AddBuildUnit(BillingId, CoreId, "Core", null, null);
    system.AddExternalSystem(ItemId.Parse("stripe"), "Stripe", null);
    CodeKey paymentsKey = CodeKey.Parse("T:Billing.Payments");
    CodeNode[] billingNodes =
    {
      new CodeNode(paymentsKey, CodeNodeKind.Type, "«class»", "Payments", null, null),
      new CodeNode(Charge.CodeKey!, CodeNodeKind.Member, "«method»", "Charge()", paymentsKey, paymentsKey),
    };
    DateTimeOffset generatedAt = DateTimeOffset.UnixEpoch;
    system.SetBuildUnitCode(BillingId, CoreId, new BuildUnitCode(generatedAt, null, billingNodes, Array.Empty<Integration>(), true));
    if (hasCallIntoBilling)
    {
      BuildUnitCode apiCode = system.BuildUnitWithId(FlowPlans.OrdersId, FlowPlans.ApiId).Code!;
      Integration[] links = apiCode.Links.Append(FlowPlans.Calls(FlowPlans.Run, Charge) with { IsFromCode = true }).ToArray();
      system.SetBuildUnitCode(FlowPlans.OrdersId, FlowPlans.ApiId, new BuildUnitCode(generatedAt, null, apiCode.Nodes, links, true));
    }

    system.SetExternalPackages(new[] { new ExternalPackage("Serilog", "1.0.0", false, Array.Empty<CodeNode>()) });
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, null);
    return system;
  }

  internal static NoteThread ThreadOn(params NoteTarget[] targets) => ThreadAt(ThreadPlace.OnItems(targets));

  internal static NoteThread ThreadAt(ThreadPlace place)
  {
    Note comment = new Note("n-00000001", "Why?", new NoteAuthor("ian@example.com", false), DateTimeOffset.UnixEpoch, null);
    return new NoteThread("t-00000001", place, comment, Array.Empty<Note>());
  }

  private static ThreadResolver ResolverFor(SoftwareSystem shown) => new ThreadResolver(shown, new CodeIndex(shown));

  private static IReadOnlyDictionary<string, string?> Fields(params (string Name, string? Value)[] fields) => OverlayMergeTests.Fields(fields);

  [Fact]
  public void Resolve_ACommentOnARegion_FindsItAfterARename()
  {
    // Given
    SoftwareSystem system = ShopWithBillingInARegion();
    NoteThread thread = ThreadOn(NoteTarget.ForItem(PlanItemRef.ForRegion(CoreId)));
    PlanThreads saved = ThreadFiles.FromDocument(ThreadFiles.ToDocument(PlanThreads.Of(new[] { thread })));
    Region region = system.RegionWithId(CoreId);
    system.EditRegion(CoreId, CoreId, "Heart", null, region.Shape, false, region.Color);

    // When
    IReadOnlyList<NoteThread> resolved = ResolverFor(system).Resolve(saved.All);

    // Then
    Assert.Equal(PlanItemRef.ForRegion(CoreId), Assert.Single(Assert.Single(resolved).Place.Targets).Item);
  }

  [Fact]
  public void FoundTargets_ALineAtARegion_FoundByALinkOfANodeInIt()
  {
    // Given
    PlanItemRef region = PlanItemRef.ForRegion(CoreId);
    NoteTarget intoTheRegion = NoteTarget.ForLine(new NoteLine(Orders, region, IntegrationCatalog.DependsOnId));
    NoteTarget outOfTheRegion = NoteTarget.ForLine(new NoteLine(region, Orders, IntegrationCatalog.DependsOnId));
    ThreadResolver resolver = ResolverFor(ShopWithBillingInARegion());

    // When
    IReadOnlyList<NoteTarget> found = resolver.FoundTargets(ThreadOn(intoTheRegion, outOfTheRegion));

    // Then
    Assert.Equal(new[] { intoTheRegion }, found);
  }

  private static SoftwareSystem ShopWithBillingInARegion()
  {
    SoftwareSystem system = Shop();
    Region region = new Region(CoreId, "Core", RegionColor.Parse("#F8BBD0"), MapLevelKey.ForSystem())
    {
      Shape = RegionShape.Circle,
      Nodes = new[] { PlacedNode.ForComponent(BillingId) },
    };
    system.AddRegion(region);
    return system;
  }
}
