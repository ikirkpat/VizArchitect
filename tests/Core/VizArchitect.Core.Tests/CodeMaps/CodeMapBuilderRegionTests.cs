using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.CodeMaps;

public class CodeMapBuilderRegionTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");
  private static readonly ItemId OuterId = ItemId.Parse("outer");
  private static readonly ItemId InnerId = ItemId.Parse("inner");
  private static readonly ItemId ThirdId = ItemId.Parse("third");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeOwner Core = CodeOwner.ForBuildUnit(OrdersId, CoreId);
  private static readonly RegionColor Pink = RegionColor.Parse("#F8BBD0");
  private static readonly MapLevelKey SystemLevel = MapLevelKey.ForSystem();
  private static readonly PlacedNode Orders = PlacedNode.ForComponent(OrdersId);

  [Fact]
  public void Build_WithoutShowsRegions_IsTodaysMap()
  {
    // Given
    SoftwareSystem system = SystemWith(NewRegion(OuterId) with { Nodes = new[] { Orders } });

    // When
    CodeMap map = Build(system, CodeScope.ForSystem(), false);

    // Then
    Assert.Equal(new[] { "Orders", "Billing" }, map.Boxes.Select(box => box.Name));
  }

  [Fact]
  public void Build_PutsAPlacedNodeInItsRegionInsteadOfItsParentBox()
  {
    // Given
    PlacedNode root = PlacedNode.ForCode(Api, CodeKey.Parse("T:Shop.Root"));
    SoftwareSystem system = SystemWith(NewRegion(OuterId) with { Nodes = new[] { root } });
    CodeBoxKey[] expanded = { new CodeBoxKey(Api, null), new CodeBoxKey(Api, CodeKey.Parse("N:Shop")) };

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId), true, expanded);

    // Then
    CodeMapBox region = RegionBox(map.Boxes, OuterId);
    Assert.Equal(new[] { "T:Shop.Root" }, CodeMapBuilderTests.KeysOf(region.Children));
    Assert.True(region.IsExpanded);
    Assert.Equal(CodeMapBuilder.RegionKindLabel, region.KindLabel);
    CodeMapBox api = map.Boxes.Single(box => box.Key == new CodeBoxKey(Api, null));
    CodeMapBox shop = Assert.Single(api.Children);
    Assert.Equal(new[] { "N:Shop.Orders" }, CodeMapBuilderTests.KeysOf(shop.Children));
  }

  [Fact]
  public void Build_LeavesOutARegionWhoseNodesAreOnlyImplicitlyHere()
  {
    // Given
    SoftwareSystem system = SystemWith(NewRegion(OuterId) with { Nodes = new[] { Orders } });

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId), true);

    // Then
    Assert.DoesNotContain(map.Boxes, box => box.Key.Owner.IsRegion);
  }

  [Fact]
  public void Build_ShowsARegionWhereverOneNestedInItShows()
  {
    // Given
    MapLevelKey elsewhere = MapLevelKey.ForWorld();
    SoftwareSystem system = SystemWith(
      NewRegion(OuterId, elsewhere),
      NewRegion(InnerId, elsewhere) with { ParentId = OuterId, Nodes = new[] { Orders } });

    // When
    CodeMap map = Build(system, CodeScope.ForSystem(), true);

    // Then
    Assert.Equal(new[] { "Billing", "outer" }, map.Boxes.Select(box => box.Name));
    CodeMapBox inner = RegionBox(RegionBox(map.Boxes, OuterId).Children, InnerId);
    Assert.Equal(new[] { "Orders" }, inner.Children.Select(box => box.Name));
  }

  [Fact]
  public void Build_ShowsAnEmptyRegionOnItsHomeLevel()
  {
    // Given
    PlacedNode notHere = PlacedNode.ForCode(Api, CodeKey.Parse("T:Shop.OnAnotherMachine"));
    SoftwareSystem system = SystemWith(
      NewRegion(OuterId),
      NewRegion(InnerId) with { Nodes = new[] { notHere } },
      NewRegion(ThirdId, MapLevelKey.ForWorld()));

    // When
    CodeMap map = Build(system, CodeScope.ForSystem(), true);

    // Then
    Assert.Equal(new[] { "Orders", "Billing", "outer", "inner" }, map.Boxes.Select(box => box.Name));
    Assert.Empty(RegionBox(map.Boxes, OuterId).Children);
  }

  [Fact]
  public void Build_ShowsEveryLayerOfAnOnionIfOneShows()
  {
    // Given
    MapLevelKey elsewhere = MapLevelKey.ForWorld();
    SoftwareSystem system = SystemWith(
      NewRegion(OuterId, elsewhere) with { IsHollow = true, MiddleRegionId = InnerId },
      NewRegion(InnerId, elsewhere) with { IsHollow = true, MiddleRegionId = ThirdId, Nodes = new[] { Orders } },
      NewRegion(ThirdId, elsewhere));

    // When
    CodeMap map = Build(system, CodeScope.ForSystem(), true);

    // Then
    Assert.Equal(new[] { "Billing", "outer", "inner", "third" }, map.Boxes.Select(box => box.Name));
    Assert.Equal(InnerId, RegionBox(map.Boxes, OuterId).Region!.MiddleRegionId);
    Assert.Equal(ThirdId, RegionBox(map.Boxes, InnerId).Region!.MiddleRegionId);
  }

  [Fact]
  public void Build_ShowsOnlySubRegionsWithSomethingToShowInOrder()
  {
    // Given
    MapLevelKey elsewhere = MapLevelKey.ForWorld();
    RegionArrangement first = new RegionArrangement(SystemLevel) { Place = 0.5 };
    SoftwareSystem system = SystemWith(
      NewRegion(OuterId, elsewhere),
      SubRegion("a", 1, elsewhere) with { Nodes = new[] { Orders } },
      SubRegion("b", 2, elsewhere),
      SubRegion("c", 3, elsewhere) with { Nodes = new[] { PlacedNode.ForComponent(BillingId) }, Arrangements = new[] { first } });

    // When
    CodeMap map = Build(system, CodeScope.ForSystem(), true);

    // Then
    CodeMapBox outer = Assert.Single(map.Boxes);
    Assert.Equal(new[] { "c", "a" }, outer.Children.Select(box => box.Name));
    Assert.Equal(new int?[] { 1, 2 }, outer.Children.Select(box => box.Region!.SubRegionOrder));
    Assert.Equal(first, outer.Children[0].Region!.Arrangement);
  }

  [Fact]
  public void BuildWorldLevel_HoldsTheSystemsAndTheirRegions()
  {
    // Given
    SoftwareSystem system = SystemWith(NewRegion(OuterId) with { Nodes = new[] { PlacedNode.ForExternalSystem(PaymentsId) } });

    // When
    CodeMap map = Build(system, CodeScope.ForWorld(), true);

    // Then
    Assert.Equal(new[] { "Shop", "outer" }, map.Boxes.Select(box => box.Name));
    CodeMapBox payments = Assert.Single(RegionBox(map.Boxes, OuterId).Children);
    Assert.Equal(new CodeBoxKey(CodeOwner.ForExternalSystem(PaymentsId), null), payments.Key);
    Assert.Equal(CodeOwnership.External, payments.Ownership);
    Assert.False(payments.CanExpand);
  }

  [Fact]
  public void Build_BelowAPlacedBuildUnit_LeavesTheBoxAroundTheScopeWhereItIs()
  {
    // Given
    Integration call = CodeMapBuilderTests.Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member);
    SoftwareSystem system = SystemWith(new[] { call }, NewRegion(OuterId) with { Nodes = new[] { PlacedNode.ForBuildUnit(OrdersId, ApiId) } });

    // When
    CodeMap map = Build(system, CodeMapBuilderTests.NodeScope(Api, "N:Shop.Orders"), true);

    // Then
    Assert.DoesNotContain(map.Boxes, box => box.Key.Owner.IsRegion);
    Assert.Contains(map.Boxes.SelectMany(box => box.Children), box => box.Key == new CodeBoxKey(Api, null));
  }

  [Fact]
  public void Build_WithAPlanOpen_GivesARegionItsStatus()
  {
    // Given
    SoftwareSystem system = SystemWith(NewRegion(OuterId));
    Plan plan = new Plan(ItemId.Parse("a-plan"), "A plan", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, Array.Empty<PlanEntry>());
    PlannedSystem planned = OverlayMerge.Build(system, plan);
    CodeMapQuery query = new CodeMapQuery(CodeScope.ForSystem(), Array.Empty<CodeBoxKey>(), false, CodeGrouping.Namespace, ShowsRegions: true);

    // When
    CodeMap map = CodeMapBuilder.Build(planned.Shown, new CodeIndex(planned.Shown), query, Array.Empty<BuildUnitKey>(), planned);

    // Then
    Assert.Equal(new[] { PlanStatus.Unchanged }, RegionBox(map.Boxes, OuterId).PlanStatus?.Statuses);
  }

  [Fact]
  public void Build_ConnectedRegionsShownHere_HaveALineBetweenThem()
  {
    // Given
    SoftwareSystem system = SystemWith(NewRegion(OuterId), NewRegion(InnerId), NewRegion(ThirdId, MapLevelKey.ForWorld()));
    Integration shown = DependsOn(OuterId, InnerId);
    system.AddIntegration(shown);
    system.AddIntegration(DependsOn(OuterId, ThirdId));

    // When
    CodeMap map = Build(system, CodeScope.ForSystem(), true);
    CodeMap withoutRegions = Build(system, CodeScope.ForSystem(), false);

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(new CodeBoxKey(CodeOwner.ForRegion(OuterId), null), line.From);
    Assert.Equal(new CodeBoxKey(CodeOwner.ForRegion(InnerId), null), line.To);
    Assert.Equal(IntegrationCatalog.DependsOnId, line.PatternId);
    Assert.Equal(shown, line.SavedLink);
    Assert.False(line.IsRollUp);
    Assert.Empty(withoutRegions.Lines);
  }

  [Fact]
  public void Build_ALineIntoAClosedRegion_EndsAtItAsDependsOnEvenInALoop()
  {
    // Given
    Integration callOut = CodeMapBuilderTests.Calls(Api, "M:Shop.Root.Run", Core, "T:Shop.Core.Rule", ItemKind.Type);
    Region outer = NewRegion(OuterId) with { Nodes = new[] { PlacedNode.ForBuildUnit(OrdersId, ApiId) } };
    SoftwareSystem system = SystemWith(new[] { callOut }, outer, NewRegion(InnerId) with { ParentId = OuterId });
    system.AddIntegration(References(CoreId, ApiId));

    // When
    CodeMap map = BuildClosed(system, CodeScope.ForComponent(OrdersId), OuterId);

    // Then
    CodeMapBox closed = RegionBox(map.Boxes, OuterId);
    Assert.False(closed.IsExpanded);
    Assert.True(closed.CanExpand);
    Assert.Empty(closed.Children);
    CodeBoxKey core = new CodeBoxKey(Core, null);
    Assert.Equal(new[] { (closed.Key, core), (core, closed.Key) }, map.Lines.Select(line => (line.From, line.To)));
    Assert.All(map.Lines, line => Assert.Equal((IntegrationCatalog.DependsOnId, true, 1), (line.PatternId, line.IsRollUp, line.Count)));
    Assert.Null(map.Lines[1].SavedLink);
  }

  [Fact]
  public void Build_AClosedRegionsLineAndOneMadeByHand_AreOneLineWithABreakdown()
  {
    // Given
    Region outer = NewRegion(OuterId) with { Nodes = new[] { PlacedNode.ForBuildUnit(OrdersId, ApiId) } };
    Region inner = NewRegion(InnerId) with { Nodes = new[] { PlacedNode.ForBuildUnit(OrdersId, CoreId) } };
    SoftwareSystem system = SystemWith(outer, inner, NewRegion(ThirdId, MapLevelKey.ForComponent(OrdersId)) with { ParentId = OuterId });
    system.AddIntegration(References(ApiId, CoreId));
    system.AddIntegration(DependsOn(OuterId, InnerId));
    system.AddIntegration(DependsOn(ThirdId, InnerId));

    // When
    CodeMap map = BuildClosed(system, CodeScope.ForComponent(OrdersId), OuterId, InnerId);

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal((IntegrationCatalog.DependsOnId, 2), (line.PatternId, line.Count));
    Assert.Equal(DependsOn(OuterId, InnerId), line.SavedLink);
    Assert.Equal(new[] { IntegrationCatalog.PackageReferenceId, IntegrationCatalog.DependsOnId }, line.Breakdown.Select(part => part.PatternId));
  }

  [Fact]
  public void BuildRegionLevel_ShowsAllItsNodesAndNestedRegionsButNotWhatItSurrounds()
  {
    // Given
    PlacedNode billing = PlacedNode.ForComponent(BillingId);
    PlacedNode core = PlacedNode.ForBuildUnit(OrdersId, CoreId);
    PlacedNode root = PlacedNode.ForCode(Api, CodeKey.Parse("T:Shop.Root"));
    PlacedNode payments = PlacedNode.ForExternalSystem(PaymentsId);
    ItemId emptyId = ItemId.Parse("empty");
    Integration call = CodeMapBuilderTests.Calls(Api, "M:Shop.Root.Run", Core, "T:Shop.Core.Rule", ItemKind.Type);
    SoftwareSystem system = SystemWith(
      new[] { call },
      NewRegion(OuterId) with { IsHollow = true, MiddleRegionId = ThirdId, Nodes = new[] { billing, core, payments } },
      NewRegion(InnerId) with { ParentId = OuterId, Nodes = new[] { root } },
      NewRegion(emptyId) with { ParentId = OuterId },
      NewRegion(ThirdId));

    // When
    CodeMap map = Build(system, CodeScope.ForBox(new CodeBoxKey(CodeOwner.ForRegion(OuterId), null)), true);

    // Then
    Assert.Equal(new[] { "Billing", "Orders Core", "Payments", "inner", "empty" }, map.Boxes.Select(box => box.Name));
    Assert.False(map.Boxes[0].CanExpand);
    Assert.Equal(new[] { "T:Shop.Root" }, CodeMapBuilderTests.KeysOf(RegionBox(map.Boxes, InnerId).Children));
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Root")), line.From);
    Assert.Equal(new CodeBoxKey(Core, null), line.To);
    Assert.Equal(new[] { "outer" }, map.Path.Select(crumb => crumb.Name));
  }

  [Fact]
  public void BuildRegionLevel_NamesEachRegionAroundItOnTheWayDown()
  {
    // Given
    SoftwareSystem system = SystemWith(
      NewRegion(OuterId),
      NewRegion(InnerId) with { ParentId = OuterId },
      NewRegion(ThirdId) with { ParentId = InnerId });

    // When
    CodeMap map = Build(system, CodeScope.ForBox(new CodeBoxKey(CodeOwner.ForRegion(ThirdId), null)), true);

    // Then
    Assert.Equal(new[] { "outer", "inner", "third" }, map.Path.Select(crumb => crumb.Name));
    Assert.Equal(new[] { OuterId, InnerId, ThirdId }, map.Path.Select(crumb => crumb.Scope.Box!.Owner.RegionId));
  }

  [Fact]
  public void BuildRegionLevel_OfARegionThatsGone_IsRefused()
  {
    // Given
    SoftwareSystem system = SystemWith(NewRegion(OuterId));
    CodeScope gone = CodeScope.ForBox(new CodeBoxKey(CodeOwner.ForRegion(InnerId), null));

    // When
    Action build = () => Build(system, gone, true);

    // Then
    Assert.Throws<DomainRuleException>(build);
  }

  private static CodeMap BuildClosed(SoftwareSystem system, CodeScope scope, params ItemId[] closedRegions)
  {
    List<CodeBoxKey> closed = closedRegions.Select(id => new CodeBoxKey(CodeOwner.ForRegion(id), null)).ToList();
    CodeMapQuery query = new CodeMapQuery(scope, Array.Empty<CodeBoxKey>(), false, CodeGrouping.Namespace, Collapsed: closed, ShowsRegions: true);
    return CodeMapBuilder.Build(system, new CodeIndex(system), query, Array.Empty<BuildUnitKey>());
  }

  private static Integration References(ItemId sourceId, ItemId targetId)
  {
    LinkEnd source = LinkEnd.ForBuildUnit(OrdersId, sourceId);
    LinkEnd target = LinkEnd.ForBuildUnit(OrdersId, targetId);
    return new Integration(source, IntegrationCatalog.SourceReferenceId, target, IntegrationCatalog.SourceCodeId, IntegrationCatalog.PackageReferenceId);
  }

  private static Integration DependsOn(ItemId sourceId, ItemId targetId)
  {
    return new Integration(
      LinkEnd.ForRegion(sourceId),
      IntegrationCatalog.DependentRegionId,
      LinkEnd.ForRegion(targetId),
      IntegrationCatalog.NeededRegionId,
      IntegrationCatalog.DependsOnId);
  }

  private static CodeMap Build(SoftwareSystem system, CodeScope scope, bool showsRegions, params CodeBoxKey[] expanded)
  {
    CodeMapQuery query = new CodeMapQuery(scope, expanded, false, CodeGrouping.Namespace, ShowsRegions: showsRegions);
    return CodeMapBuilder.Build(system, new CodeIndex(system), query, Array.Empty<BuildUnitKey>());
  }

  private static CodeMapBox RegionBox(IEnumerable<CodeMapBox> boxes, ItemId id)
  {
    return boxes.Single(box => box.Key.Owner.RegionId == id);
  }

  private static Region NewRegion(ItemId id, MapLevelKey? home = null)
  {
    return new Region(id, id.Value, Pink, home ?? SystemLevel) { Shape = RegionShape.Rectangle };
  }

  // A sub-region of the outer region, added in this order.
  private static Region SubRegion(string id, int number, MapLevelKey home)
  {
    return new Region(ItemId.Parse(id), id, Pink, home) { ParentId = OuterId, SubRegionNumber = number };
  }

  // The shop: Orders, with the API's code, an empty Billing, and the Payments external system.
  private static SoftwareSystem SystemWith(params Region[] regions) => SystemWith(Array.Empty<Integration>(), regions);

  private static SoftwareSystem SystemWith(Integration[] codeLinks, params Region[] regions)
  {
    SoftwareSystem shop = CodeMapBuilderTests.SystemWithApiCode(codeLinks);
    shop.AddComponent(BillingId, "Billing", null);
    ExternalSystem payments = new ExternalSystem(PaymentsId, "Payments", null, shop.Id);
    return SoftwareSystem.Restore(shop.Id, shop.Name, null, null, null, shop.Components, externalSystems: new[] { payments }, regions: regions);
  }
}
