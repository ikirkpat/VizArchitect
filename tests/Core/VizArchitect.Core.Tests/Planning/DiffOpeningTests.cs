using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;

namespace VizArchitect.Core.Tests.Planning;

public class DiffOpeningTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeOwner Core = CodeOwner.ForBuildUnit(OrdersId, ItemId.Parse("core"));
  private static readonly CodeBoxKey ApiBox = new CodeBoxKey(Api, null);
  private static readonly CodeBoxKey ShopNamespace = new CodeBoxKey(Api, CodeKey.Parse("N:Shop"));
  private static readonly CodeBoxKey OrdersNamespace = new CodeBoxKey(Api, CodeKey.Parse("N:Shop.Orders"));
  private static readonly CodeBoxKey OrderType = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Orders.Order"));
  private static readonly CodeBoxKey SaveMember = new CodeBoxKey(Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));
  private static readonly CodeBoxKey RootType = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Root"));
  private static readonly CodeBoxKey RunMember = new CodeBoxKey(Api, CodeKey.Parse("M:Shop.Root.Run"));
  private static readonly CodeBoxKey LineType = new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Orders.Order.Line"));
  private static readonly CodeBoxKey TotalMember = new CodeBoxKey(Api, CodeKey.Parse("M:Shop.Orders.Order.Line.Total"));
  private static readonly CodeBoxKey WriteMember = new CodeBoxKey(Core, CodeKey.Parse("M:Core.Store.Write"));
  private static readonly CodeBoxKey ReadMember = new CodeBoxKey(Core, CodeKey.Parse("M:Core.Store.Read"));

  [Fact]
  public void Open_AClosedModifiedTypeOnTheLevel_OpensItAndNamesItInOpened()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(SystemWithApiCode(), PlanWith(Describes(SaveMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(OrdersNamespace));

    // When
    DiffOpeningResult result = Open(planned, query);

    // Then
    CodeMapBox order = Assert.Single(result.Map.Boxes, box => box.Key == OrderType);
    Assert.True(order.IsExpanded);
    Assert.Equal(new[] { OrderType }, result.Opened);
  }

  [Fact]
  public void Open_NestedDiffs_OpensEveryLayerDownToTheMembers()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(SystemWithApiCode(), PlanWith(Describes(SaveMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(ApiBox));

    // When
    DiffOpeningResult result = Open(planned, query);

    // Then
    Assert.Equal(new[] { ShopNamespace, OrdersNamespace, OrderType }, result.Opened);
    CodeMapBox save = Assert.Single(AllBoxes(result.Map), box => box.Key == SaveMember);
    Assert.False(save.IsExpanded);
  }

  [Fact]
  public void Open_AnUnchangedBoxBesideAChangedOne_StaysClosed()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(SystemWithApiCode(), PlanWith(Describes(SaveMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(ShopNamespace));

    // When
    DiffOpeningResult result = Open(planned, query);

    // Then
    CodeMapBox root = Assert.Single(result.Map.Boxes, box => box.Key == RootType);
    Assert.False(root.IsExpanded);
    Assert.DoesNotContain(RootType, result.Opened);
  }

  [Fact]
  public void Open_ACollapsedContextBoxThatIsADiff_OpensIt_AndTakesItOutOfCollapsed()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    GiveCoreCode(system, Calls(Core, "M:Core.Store.Write", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(Describes(SaveMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(new CodeBoxKey(Core, null)), collapsed: new[] { ApiBox });

    // When
    DiffOpeningResult result = Open(planned, query);

    // Then
    CodeMapBox api = Assert.Single(AllBoxes(result.Map), box => box.Key == ApiBox);
    Assert.True(api.IsExpanded);
    Assert.Contains(ApiBox, result.Opened);
  }

  [Fact]
  public void Open_AChangedPackageWithExternalPackagesOff_IsNotOpened()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", JsonOwner(), "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system);
    PlanItemRef write = PlanItemRef.ForCode(ItemKind.Member, JsonOwner(), CodeKey.Parse("M:Json.Convert.Write"));
    PlanEntry described = PlanEntry.For(write, PlanEntryChange.Changed, OverlayMergeTests.Fields((PlanFields.Description, "Writes JSON")));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(described));
    CodeMapQuery query = Query(CodeScope.ForBox(ApiBox), showsExternalPackages: false);

    // When
    DiffOpeningResult result = Open(planned, query);

    // Then
    Assert.DoesNotContain(result.Opened, box => box.Owner == JsonOwner());
  }

  [Fact]
  public void Open_WithAStartingMember_OpensOnlyTheDiffBoxesHoldingSomethingItReaches()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    GiveCoreCode(system, Calls(Core, "M:Core.Store.Write", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(Describes(SaveMember), Describes(RunMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(ShopNamespace));

    // When
    DiffOpeningResult result = Open(planned, query, WriteMember);

    // Then
    Assert.Equal(new[] { OrdersNamespace, OrderType }, result.Opened);
  }

  [Fact]
  public void Open_WithAStartingNamespace_OpensItsOwnChangedContents()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(SystemWithApiCode(), PlanWith(Describes(SaveMember), Describes(RunMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(ShopNamespace));

    // When
    DiffOpeningResult result = Open(planned, query, OrdersNamespace);

    // Then
    Assert.Equal(new[] { OrdersNamespace, OrderType }, result.Opened);
  }

  [Fact]
  public void Open_WithAStartingMember_TracesThroughABoxThatStaysClosed()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));
    GiveCoreCode(system, Calls(Core, "M:Core.Store.Read", Api, "M:Shop.Root.Run", ItemKind.Member));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(Describes(SaveMember), Describes(TotalMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(ShopNamespace));

    // When
    DiffOpeningResult result = Open(planned, query, ReadMember);

    // Then
    Assert.Contains(OrderType, result.Opened);
    Assert.DoesNotContain(LineType, result.Opened);
    Assert.DoesNotContain(RootType, result.Opened);
  }

  [Fact]
  public void Open_WithAStartingMember_DoesNotOpenAChangedBoxPastTheLastDiff()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Orders.Order.Line.Total", ItemKind.Member));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(Describes(SaveMember), DescribesType(LineType)));
    CodeMapQuery query = Query(CodeScope.ForBox(ShopNamespace));

    // When
    DiffOpeningResult result = Open(planned, query, RunMember);

    // Then
    Assert.Contains(OrderType, result.Opened);
    Assert.DoesNotContain(LineType, result.Opened);
  }

  [Fact]
  public void Open_WithAStartingMember_DoesNotOpenAChangedBoxReachedOnlyByTurningAround()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Line.Total", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(Describes(SaveMember), Describes(TotalMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(ShopNamespace));

    // When
    DiffOpeningResult result = Open(planned, query, RunMember);

    // Then
    Assert.Contains(OrderType, result.Opened);
    Assert.DoesNotContain(LineType, result.Opened);
  }

  [Fact]
  public void Open_WithAnUnchangedStartingMember_OpensTheDiffsOnItsBranchesOnly()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Orders.Order.Line.Total", ItemKind.Member));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(Describes(RunMember), DescribesType(LineType)));
    CodeMapQuery query = Query(CodeScope.ForBox(ShopNamespace));

    // When
    DiffOpeningResult result = Open(planned, query, SaveMember);

    // Then
    Assert.Contains(RootType, result.Opened);
    Assert.DoesNotContain(LineType, result.Opened);
  }

  [Fact]
  public void Open_WithAStartingMember_NamesTheBoxesHoldingAReachedItem_AsTheCallStack()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(Describes(SaveMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(ShopNamespace));

    // When
    DiffOpeningResult result = Open(planned, query, RunMember);

    // Then
    Assert.Contains(RootType, result.CallStack);
    Assert.Contains(OrdersNamespace, result.CallStack);
    Assert.Contains(OrderType, result.CallStack);
    Assert.Contains(SaveMember, result.CallStack);
    Assert.DoesNotContain(LineType, result.CallStack);
  }

  [Fact]
  public void Open_WithNoStartingBoxes_HasAnEmptyCallStack()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(SystemWithApiCode(), PlanWith(Describes(SaveMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(ShopNamespace));

    // When
    DiffOpeningResult result = Open(planned, query);

    // Then
    Assert.Empty(result.CallStack);
  }

  [Fact]
  public void Open_WithAStartingMember_PutsTheClosedHolderOfAnUnchangedMiddleStepOnTheCallStack()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Orders.Order.Line.Total", Api, "M:Shop.Root.Run", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(Describes(SaveMember)));
    CodeMapQuery query = Query(CodeScope.ForBox(ShopNamespace));

    // When
    DiffOpeningResult result = Open(planned, query, TotalMember);

    // Then
    Assert.Contains(RootType, result.CallStack);
    Assert.DoesNotContain(RunMember, result.CallStack);
  }

  [Fact(Timeout = 10000)]
  public async Task Open_ADiffBoxThatNeverOpens_IsTriedOnce()
  {
    // Given
    ItemId billingId = ItemId.Parse("billing");
    ItemId invoicesId = ItemId.Parse("invoices");
    CodeOwner invoices = CodeOwner.ForBuildUnit(billingId, invoicesId);
    CodeBoxKey invoiceType = new CodeBoxKey(invoices, CodeKey.Parse("T:Billing.Invoice"));
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", invoices, "M:Billing.Invoice.Gone", ItemKind.Member));
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(billingId, invoicesId, "Invoices", null, null);
    CodeNode[] nodes = { Node("T:Billing.Invoice", CodeNodeKind.Type, "«class»", "Invoice", null, null) };
    system.SetBuildUnitCode(billingId, invoicesId, new BuildUnitCode(DateTimeOffset.UnixEpoch, null, nodes, Array.Empty<Integration>()));
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(DescribesType(invoiceType)));
    CodeMapQuery query = Query(CodeScope.ForComponent(OrdersId));

    // When
    DiffOpeningResult result = await Task.Run(() => Open(planned, query), TestContext.Current.CancellationToken);

    // Then
    CodeBoxKey invoicesBox = new CodeBoxKey(invoices, null);
    CodeMapBox closed = Assert.Single(AllBoxes(result.Map), box => box.Key == invoicesBox);
    Assert.False(closed.IsExpanded);
    Assert.Single(result.Opened, invoicesBox);
  }

  private static DiffOpeningResult Open(PlannedSystem planned, CodeMapQuery query, params CodeBoxKey[] starting)
  {
    CodeIndex index = new CodeIndex(planned.Shown);
    return DiffOpening.Open(planned.Shown, index, query, Array.Empty<BuildUnitKey>(), planned, starting);
  }

  private static CodeMapQuery Query(CodeScope scope, IReadOnlyCollection<CodeBoxKey>? collapsed = null, bool showsExternalPackages = true)
  {
    return new CodeMapQuery(
      scope,
      Array.Empty<CodeBoxKey>(),
      false,
      CodeGrouping.Namespace,
      showsExternalPackages,
      true,
      collapsed ?? Array.Empty<CodeBoxKey>());
  }

  private static PlanEntry Describes(CodeBoxKey member)
  {
    PlanItemRef item = PlanItemRef.ForCode(ItemKind.Member, member.Owner, member.Key!);
    IReadOnlyDictionary<string, string?> fields = OverlayMergeTests.Fields((PlanFields.Description, "Changed by the plan"));
    return PlanEntry.For(item, PlanEntryChange.Changed, fields);
  }

  private static PlanEntry DescribesType(CodeBoxKey type)
  {
    PlanItemRef item = PlanItemRef.ForCode(ItemKind.Type, type.Owner, type.Key!);
    IReadOnlyDictionary<string, string?> fields = OverlayMergeTests.Fields((PlanFields.Description, "Changed by the plan"));
    return PlanEntry.For(item, PlanEntryChange.Changed, fields);
  }

  private static Plan PlanWith(params PlanEntry[] entries) => OverlayMergeTests.PlanWith(entries);

  private static CodeOwner JsonOwner() => CodeOwner.ForPackage("json@1.0.0");

  private static IEnumerable<CodeMapBox> AllBoxes(CodeMap map) => map.Boxes.SelectMany(Flatten);

  private static IEnumerable<CodeMapBox> Flatten(CodeMapBox box) => box.Children.SelectMany(Flatten).Prepend(box);
}
