using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.CodeMaps;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemRegionTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId DomainId = ItemId.Parse("domain");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId UiId = ItemId.Parse("ui");
  private static readonly MapLevelKey SystemLevel = MapLevelKey.ForSystem();
  private static readonly MapLevelKey WorldLevel = MapLevelKey.ForWorld();
  private static readonly RegionPlace[] NoPlaces = Array.Empty<RegionPlace>();
  private static readonly RegionColor Pink = RegionColor.Parse("#F8BBD0");

  [Fact]
  public void AddRegion_WithIdNameShapeAndColor_HoldsTheRegionAndItsHomeLevel()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    MapLevelKey home = MapLevelKey.ForSystem();

    // When
    system.AddRegion(new Region(DomainId, "Domain", Pink, home) { Description = "The rules", Shape = RegionShape.Circle, IsHollow = true });

    // Then
    Region region = Assert.Single(system.Regions);
    Assert.Equal(DomainId, region.Id);
    Assert.Equal("Domain", region.Name);
    Assert.Equal("The rules", region.Description);
    Assert.Equal(RegionShape.Circle, region.Shape);
    Assert.True(region.IsHollow);
    Assert.Equal(Pink, region.Color);
    Assert.Null(region.ParentId);
    Assert.Equal(home, region.Home);
    Assert.Empty(region.Nodes);
    Assert.Empty(region.Arrangements);
  }

  [Fact]
  public void AddRegion_WithATakenIdOrNameIgnoringCase_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithDomainRegion();

    // When / Then
    Assert.Throws<DomainRuleException>(() => AddRectangle(system, DomainId, "Other", null));
    Assert.Throws<DomainRuleException>(() => AddRectangle(system, OrdersId, "DOMAIN", null));
    Assert.Single(system.Regions);
  }

  [Fact]
  public void AddRegion_WithABlankName_Throws()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => AddRectangle(system, DomainId, " ", null));
    Assert.Empty(system.Regions);
  }

  [Fact]
  public void AddRegion_InsideAnother_SetsItsParent()
  {
    // Given
    SoftwareSystem system = SystemWithDomainRegion();

    // When
    AddRectangle(system, OrdersId, "Orders", DomainId);

    // Then
    Assert.Equal(DomainId, system.Regions[1].ParentId);
    Assert.Throws<DomainRuleException>(() => AddRectangle(system, ItemId.Parse("lost"), "Lost", ItemId.Parse("missing")));
  }

  private static SoftwareSystem SystemWithDomainRegion()
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    AddRectangle(system, DomainId, "Domain", null);

    return system;
  }

  private static void AddRectangle(SoftwareSystem system, ItemId id, string name, ItemId? parentId)
  {
    system.AddRegion(new Region(id, name, Pink, MapLevelKey.ForSystem()) { Shape = RegionShape.Rectangle, ParentId = parentId });
  }

  [Fact]
  public void MoveToRegion_ANodeInAnother_TakesItOutOfTheFirst()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    RegionItem web = ItemFor(CodeMoveSystems.WebOwner);
    system.MoveToRegion(Into(UiId, web), SystemLevel, NoPlaces);

    // When
    system.MoveToRegion(Into(DomainId, web), WorldLevel, NoPlaces);

    // Then
    Assert.Empty(RegionIn(system, UiId).Nodes);
    PlacedNode node = Assert.Single(RegionIn(system, DomainId).Nodes);
    Assert.Equal(PlacedNode.ForBuildUnit(CodeMoveSystems.OrdersId, CodeMoveSystems.WebId), node);
    Assert.Equal(WorldLevel, RegionIn(system, UiId).Home);
    Assert.Equal(WorldLevel, RegionIn(system, DomainId).Home);
  }

  [Fact]
  public void MoveToRegion_ToNoRegion_TakesTheNodeOut()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    RegionItem web = ItemFor(CodeMoveSystems.WebOwner);
    system.MoveToRegion(Into(UiId, web), SystemLevel, NoPlaces);

    // When
    system.MoveToRegion(Into(null, web), SystemLevel, NoPlaces);

    // Then
    Assert.All(system.Regions, region => Assert.Empty(region.Nodes));
  }

  [Fact]
  public void MoveToRegion_SomethingInsideAPlacedNode_ThrowsNamingTheNode()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    system.MoveToRegion(Into(UiId, ItemFor(CodeOwner.ForComponent(CodeMoveSystems.OrdersId))), SystemLevel, NoPlaces);

    // When
    DomainRuleException placing = Assert.Throws<DomainRuleException>(
      () => system.MoveToRegion(Into(DomainId, ItemFor(CodeMoveSystems.WebOwner)), SystemLevel, NoPlaces));
    DomainRuleException takingOut = Assert.Throws<DomainRuleException>(
      () => system.MoveToRegion(Into(null, ItemFor(CodeMoveSystems.WebOwner)), SystemLevel, NoPlaces));

    // Then
    Assert.Equal("\"Web\" is inside \"Orders\", which is in the region \"ui\". Take \"Orders\" out of the region first.", placing.Message);
    Assert.Equal(placing.Message, takingOut.Message);
    Assert.Empty(RegionIn(system, DomainId).Nodes);
  }

  [Theory]
  [InlineData("N:Files")]
  [InlineData("D:Pages")]
  [InlineData("F:Pages/Start.cs")]
  public void MoveToRegion_ANodeInAPlacedFolderOrNamespace_Throws(string holderKey)
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    CodeNode[] nodes =
    {
      CodeMapBuilderTests.Node("N:Files", CodeNodeKind.Namespace, "«namespace»", "Files", null, null),
      CodeMapBuilderTests.Node("D:Pages", CodeNodeKind.Folder, "«folder»", "Pages", null, null),
      CodeMapBuilderTests.Node("F:Pages/Start.cs", CodeNodeKind.File, "«file»", "Start.cs", null, "D:Pages"),
      CodeMapBuilderTests.Node("T:Files.Start", CodeNodeKind.Type, "«class»", "Start", "N:Files", "F:Pages/Start.cs"),
    };
    BuildUnitCode code = new BuildUnitCode(DateTimeOffset.UnixEpoch, null, nodes, Array.Empty<Integration>(), true);
    system.SetBuildUnitCode(CodeMoveSystems.OrdersId, CodeMoveSystems.WebId, code);
    RegionItem holder = new RegionItem(CodeMoveSystems.WebOwner, CodeKey.Parse(holderKey));
    system.MoveToRegion(Into(UiId, holder), SystemLevel, NoPlaces);
    RegionItem type = new RegionItem(CodeMoveSystems.WebOwner, CodeKey.Parse("T:Files.Start"));

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.MoveToRegion(Into(DomainId, type), SystemLevel, NoPlaces));
  }

  [Fact]
  public void MoveToRegion_ANodeHoldingPlacedNodes_DropsTheirPlacements()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    system.AddPackageGroup(ItemId.Parse("formats"), "Formats", null, new[] { "Json" }, null);
    RegionItem page = new RegionItem(CodeMoveSystems.WebOwner, CodeMoveSystems.Page);
    RegionItem pay = ItemFor(CodeMoveSystems.PayOwner);
    system.MoveToRegion(Into(UiId, page, pay, ItemFor(CodeMoveSystems.JsonOwner)), SystemLevel, NoPlaces);
    RegionItem orders = ItemFor(CodeOwner.ForComponent(CodeMoveSystems.OrdersId));
    RegionItem formats = ItemFor(CodeOwner.ForPackageGroup(ItemId.Parse("formats")));

    // When
    system.MoveToRegion(Into(DomainId, orders, formats), SystemLevel, NoPlaces);

    // Then
    Assert.Equal(new[] { PlacedNode.ForBuildUnit(CodeMoveSystems.BillingId, CodeMoveSystems.PayId) }, RegionIn(system, UiId).Nodes);
    Assert.Equal(
      new[] { PlacedNode.ForComponent(CodeMoveSystems.OrdersId), PlacedNode.ForPackageGroup(ItemId.Parse("formats")) },
      RegionIn(system, DomainId).Nodes);
  }

  [Fact]
  public void MoveToRegion_TheOpenSystem_Throws()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.MoveToRegion(Into(DomainId, ItemFor(CodeOwner.ForSystem(ShopId))), WorldLevel, NoPlaces));
  }

  [Fact]
  public void MoveToRegion_NeverChangesTheNodesOwnParent()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    RegionItem page = new RegionItem(CodeMoveSystems.WebOwner, CodeMoveSystems.Page);

    // When
    system.MoveToRegion(Into(DomainId, page, ItemFor(CodeMoveSystems.DomainOwner)), SystemLevel, NoPlaces);

    // Then
    Assert.Equal(CodeMoveSystems.WebNamespace, system.CodeNodeOf(CodeMoveSystems.WebOwner, CodeMoveSystems.Page)!.NamespaceParent);
    Assert.Equal(
      new[] { CodeMoveSystems.WebId, CodeMoveSystems.DomainId },
      system.ComponentWithId(CodeMoveSystems.OrdersId).BuildUnits.Select(buildUnit => buildUnit.Id));
  }

  [Fact]
  public void MoveToRegion_ARegion_ClearsItsSavedArrangements()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    RegionPlace first = new RegionPlace(UiId, new RegionArrangement(SystemLevel) { Center = new RegionSpot(5, 6), Rotation = 30 });
    RegionPlace onWorld = new RegionPlace(UiId, new RegionArrangement(WorldLevel) { Center = new RegionSpot(1, 2) });
    system.MoveToRegion(Into(null, RegionItemFor(UiId)), SystemLevel, new[] { first, onWorld });
    RegionArrangement dropped = new RegionArrangement(SystemLevel) { Center = new RegionSpot(40, 0) };

    // When
    system.MoveToRegion(Into(DomainId, RegionItemFor(UiId)), SystemLevel, new[] { new RegionPlace(UiId, dropped) });

    // Then
    Region ui = RegionIn(system, UiId);
    Assert.Equal(DomainId, ui.ParentId);
    Assert.Equal(new[] { dropped }, ui.Arrangements);
  }

  [Fact]
  public void MoveToRegion_ARegionIntoItselfOrOneInsideIt_Throws()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    system.MoveToRegion(Into(DomainId, RegionItemFor(UiId)), SystemLevel, NoPlaces);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.MoveToRegion(Into(DomainId, RegionItemFor(DomainId)), SystemLevel, NoPlaces));
    Assert.Throws<DomainRuleException>(() => system.MoveToRegion(Into(UiId, RegionItemFor(DomainId)), SystemLevel, NoPlaces));
    Assert.Null(RegionIn(system, DomainId).ParentId);
  }

  [Fact]
  public void MoveToRegion_ASubRegionTakenOut_BecomesAnOrdinaryRectangle()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    ItemId partId = ItemId.Parse("part");
    system.AddRegion(new Region(partId, "part", Pink, SystemLevel) { ParentId = DomainId, SubRegionNumber = 1 });

    // When
    system.MoveToRegion(Into(null, RegionItemFor(partId)), SystemLevel, NoPlaces);

    // Then
    Region part = RegionIn(system, partId);
    Assert.False(part.IsSubRegion);
    Assert.Null(part.ParentId);
    Assert.Equal(RegionShape.Rectangle, part.Shape);
  }

  [Fact]
  public void MoveToRegion_ARegionInAMiddle_LeavesTheMiddleWithTheSharedSize()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    ItemId ringId = ItemId.Parse("ring");
    RegionSize shared = new RegionSize(80, 60);
    system.AddRegion(new Region(ringId, "ring", Pink, SystemLevel)
    {
      Shape = RegionShape.Circle,
      IsHollow = true,
      MiddleRegionId = UiId,
      Arrangements = new[] { new RegionArrangement(SystemLevel) { MiddleSize = shared } },
    });

    // When
    system.MoveToRegion(Into(DomainId, RegionItemFor(UiId)), SystemLevel, NoPlaces);

    // Then
    Assert.Null(RegionIn(system, ringId).MiddleRegionId);
    Assert.Equal(DomainId, RegionIn(system, UiId).ParentId);
    Assert.Equal(new[] { new RegionArrangement(SystemLevel) { Size = shared } }, RegionIn(system, UiId).Arrangements);
  }

  [Fact]
  public void MoveToRegion_ARegionWithWhatsInIt_KeepsItsContentsInIt()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    RegionItem web = ItemFor(CodeMoveSystems.WebOwner);
    system.MoveToRegion(Into(UiId, web), SystemLevel, NoPlaces);

    // When
    system.MoveToRegion(Into(DomainId, RegionItemFor(UiId), web), SystemLevel, NoPlaces);

    // Then
    Assert.Equal(DomainId, RegionIn(system, UiId).ParentId);
    Assert.Single(RegionIn(system, UiId).Nodes);
    Assert.Empty(RegionIn(system, DomainId).Nodes);
  }

  [Fact]
  public void WhatMoveDrops_ListsExactlyWhatMoveToRegionDrops()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    system.AddIntegration(DependsOn(UiId, DomainId));
    system.AddIntegration(DependsOn(UiId, OrdersId));
    RegionItem page = new RegionItem(CodeMoveSystems.WebOwner, CodeMoveSystems.Page);
    system.MoveToRegion(Into(OrdersId, page), SystemLevel, NoPlaces);
    RegionMove move = Into(DomainId, RegionItemFor(UiId), ItemFor(CodeMoveSystems.WebOwner));

    // When
    RegionMoveDrops drops = system.WhatMoveDrops(move);
    bool wasPlaced = RegionIn(system, OrdersId).Nodes.Count == 1;
    system.MoveToRegion(move, SystemLevel, NoPlaces);

    // Then
    DroppedPlacement placement = Assert.Single(drops.Placements);
    Assert.Equal(OrdersId, placement.Region.Id);
    Assert.Equal(PlacedNode.ForCode(CodeMoveSystems.WebOwner, CodeMoveSystems.Page), placement.Node);
    Assert.Equal(new[] { DependsOn(UiId, DomainId) }, drops.Connections);
    Assert.True(wasPlaced);
    Assert.Empty(RegionIn(system, OrdersId).Nodes);
    Assert.Equal(new[] { DependsOn(UiId, OrdersId) }, system.Integrations.Where(link => link.Source.Kind == ItemKind.Region));
  }

  [Fact]
  public void MovingAPlacedCodeItemIntoAPlacedParent_DropsItsPlacement()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    system.MoveToRegion(Into(UiId, new RegionItem(CodeMoveSystems.WebOwner, CodeMoveSystems.Page)), SystemLevel, NoPlaces);
    system.MoveToRegion(Into(DomainId, new RegionItem(CodeMoveSystems.PayOwner, CodeMoveSystems.PayNamespace)), SystemLevel, NoPlaces);

    // When
    system.MovePlannedCodeNode(CodeMoveSystems.WebOwner, CodeMoveSystems.Page, CodeMoveSystems.PayOwner, CodeMoveSystems.PayNamespace);

    // Then
    Assert.Empty(RegionIn(system, UiId).Nodes);
    Assert.Single(RegionIn(system, DomainId).Nodes);
  }

  // The shop with three rectangles side by side.
  private static SoftwareSystem ShopWithRegions()
  {
    SoftwareSystem system = CodeMoveSystems.Shop();
    foreach (ItemId id in new[] { UiId, DomainId, OrdersId })
    {
      AddRectangle(system, id, id.Value, null);
    }

    return system;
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

  private static RegionMove Into(ItemId? regionId, params RegionItem[] items) => new RegionMove(items, regionId);

  private static RegionItem ItemFor(CodeOwner owner) => new RegionItem(owner, null);

  private static RegionItem RegionItemFor(ItemId id) => new RegionItem(CodeOwner.ForRegion(id), null);

  private static Region RegionIn(SoftwareSystem system, ItemId id) => system.Regions.Single(region => region.Id == id);

  [Fact]
  public void ArrangeRegions_ReplacesOnlyThatLevelsArrangement()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    RegionArrangement onWorld = new RegionArrangement(WorldLevel) { Center = new RegionSpot(1, 2) };
    RegionArrangement first = new RegionArrangement(SystemLevel) { Center = new RegionSpot(5, 6), Rotation = 30 };
    system.ArrangeRegions(new[] { new RegionPlace(UiId, onWorld), new RegionPlace(UiId, first) });
    RegionArrangement second = new RegionArrangement(SystemLevel) { Size = new RegionSize(300, 200) };

    // When
    system.ArrangeRegions(new[] { new RegionPlace(UiId, second) });

    // Then
    Assert.Equal(new[] { onWorld, second }, RegionIn(system, UiId).Arrangements);
    Assert.Empty(RegionIn(system, DomainId).Arrangements);
  }

  [Fact]
  public void ArrangeRegions_KeepsRotationFrom0To360AndRefusesASizeOfZero()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();

    // When
    system.ArrangeRegions(new[] { PlaceOf(UiId, new RegionArrangement(SystemLevel) { Rotation = -90 }) });
    system.ArrangeRegions(new[] { PlaceOf(DomainId, new RegionArrangement(SystemLevel) { Rotation = 720 }) });

    // Then
    Assert.Equal(270, Assert.Single(RegionIn(system, UiId).Arrangements).Rotation);
    Assert.Empty(RegionIn(system, DomainId).Arrangements);
    RegionPlace flat = PlaceOf(UiId, new RegionArrangement(SystemLevel) { Size = new RegionSize(0, 50) });
    RegionPlace nowhere = PlaceOf(UiId, new RegionArrangement(SystemLevel) { Center = new RegionSpot(double.NaN, 0) });
    RegionPlace solidMiddle = PlaceOf(UiId, new RegionArrangement(SystemLevel) { MiddleSize = new RegionSize(10, 10) });
    RegionPlace notAPart = PlaceOf(UiId, new RegionArrangement(SystemLevel) { Share = 0.5 });
    Assert.All(new[] { flat, nowhere, solidMiddle, notAPart }, place => Assert.Throws<DomainRuleException>(() => system.ArrangeRegions(new[] { place })));
    Assert.Equal(270, Assert.Single(RegionIn(system, UiId).Arrangements).Rotation);
  }

  [Fact]
  public void ArrangeRegions_ASurroundedRegionsSize_IsSavedAsTheOuterOnesMiddle()
  {
    // Given
    SoftwareSystem system = ShopWithRing(out ItemId ringId);
    system.SurroundRegion(UiId, ringId, SystemLevel, NoPlaces);
    RegionSize size = new RegionSize(80, 60);

    // When
    system.ArrangeRegions(new[] { PlaceOf(UiId, new RegionArrangement(SystemLevel) { Rotation = 45, Size = size }) });
    system.ArrangeRegions(new[] { PlaceOf(UiId, new RegionArrangement(SystemLevel) { Rotation = 50 }) });

    // Then
    Assert.Equal(new[] { new RegionArrangement(SystemLevel) { MiddleSize = size } }, RegionIn(system, ringId).Arrangements);
    Assert.Equal(new[] { new RegionArrangement(SystemLevel) { Rotation = 50 } }, RegionIn(system, UiId).Arrangements);
  }

  [Fact]
  public void ArrangeRegions_ASubRegion_TakesAShareButNoPositionRotationOrSize()
  {
    // Given
    SoftwareSystem system = ShopDividedInThree();
    ItemId partId = ItemId.Parse("part-3");
    system.MoveSubRegion(partId, null, SystemLevel);
    double? place = Assert.Single(RegionIn(system, partId).Arrangements).Place;

    // When
    system.ArrangeRegions(new[] { PlaceOf(partId, new RegionArrangement(SystemLevel) { Share = 0.25 }) });

    // Then
    Assert.Equal(new[] { new RegionArrangement(SystemLevel) { Place = place, Share = 0.25 } }, RegionIn(system, partId).Arrangements);
    RegionArrangement[] refused =
    {
      new RegionArrangement(SystemLevel) { Center = new RegionSpot(1, 1) },
      new RegionArrangement(SystemLevel) { Rotation = 10 },
      new RegionArrangement(SystemLevel) { Size = new RegionSize(10, 10) },
      new RegionArrangement(SystemLevel) { Share = 0 },
      new RegionArrangement(SystemLevel) { Share = 1.1 },
    };
    Assert.All(refused, arrangement => Assert.Throws<DomainRuleException>(() => system.ArrangeRegions(new[] { PlaceOf(partId, arrangement) })));
  }

  [Fact]
  public void SurroundRegion_GivesTheMiddleTheInnerOnesSizeAndClearsItsOwnPlace()
  {
    // Given
    SoftwareSystem system = ShopWithRing(out ItemId ringId);
    RegionSize size = new RegionSize(80, 60);
    system.MoveToRegion(Into(DomainId, RegionItemFor(UiId)), SystemLevel, NoPlaces);
    system.ArrangeRegions(new[] { PlaceOf(UiId, new RegionArrangement(SystemLevel) { Center = new RegionSpot(5, 6), Rotation = 30, Size = size }) });

    // When
    system.SurroundRegion(UiId, ringId, SystemLevel, NoPlaces);

    // Then
    Region ui = RegionIn(system, UiId);
    Region ring = RegionIn(system, ringId);
    Assert.Equal(UiId, ring.MiddleRegionId);
    Assert.Equal(size, Assert.Single(ring.Arrangements).MiddleSize);
    Assert.Null(ui.ParentId);
    Assert.Equal(new[] { new RegionArrangement(SystemLevel) { Rotation = 30 } }, ui.Arrangements);
  }

  [Fact]
  public void SurroundRegion_TakenOut_GivesTheInnerOneTheSharedSizeOnEveryLevel()
  {
    // Given
    SoftwareSystem system = ShopWithRing(out ItemId ringId);
    system.MoveToRegion(Into(DomainId, RegionItemFor(ringId)), SystemLevel, NoPlaces);
    system.SurroundRegion(UiId, ringId, SystemLevel, NoPlaces);
    RegionSize onSystem = new RegionSize(80, 60);
    RegionSize onWorld = new RegionSize(40, 30);
    system.ArrangeRegions(new[]
    {
      PlaceOf(ringId, new RegionArrangement(SystemLevel) { MiddleSize = onSystem }),
      PlaceOf(ringId, new RegionArrangement(WorldLevel) { MiddleSize = onWorld }),
    });

    // When
    system.SurroundRegion(UiId, null, SystemLevel, NoPlaces);

    // Then
    Region ui = RegionIn(system, UiId);
    Assert.Equal(DomainId, ui.ParentId);
    Assert.Equal(new RegionSize?[] { onSystem, onWorld }, ui.Arrangements.Select(arrangement => arrangement.Size));
    Assert.Null(RegionIn(system, ringId).MiddleRegionId);
    Assert.Equal(onSystem, RegionIn(system, ringId).Arrangements[0].MiddleSize);
  }

  [Fact]
  public void MoveToRegion_AHollowRegion_TakesWhatItSurroundsAlong()
  {
    // Given
    SoftwareSystem system = ShopWithRing(out ItemId ringId);
    system.SurroundRegion(UiId, ringId, SystemLevel, NoPlaces);

    // When
    system.MoveToRegion(Into(DomainId, RegionItemFor(ringId)), SystemLevel, NoPlaces);

    // Then
    Assert.Equal(UiId, RegionIn(system, ringId).MiddleRegionId);
    Assert.Equal(DomainId, new RegionNesting(system.Regions).ParentOf(UiId));
  }

  [Fact]
  public void ArrangeRegions_GivingASurroundedRegionAPosition_TakesItOut()
  {
    // Given
    SoftwareSystem system = ShopWithRing(out ItemId ringId);
    system.SurroundRegion(UiId, ringId, SystemLevel, NoPlaces);
    RegionArrangement beside = new RegionArrangement(SystemLevel) { Center = new RegionSpot(500, 0), Size = new RegionSize(90, 90) };

    // When
    system.ArrangeRegions(new[] { PlaceOf(UiId, beside) });

    // Then
    Assert.Null(RegionIn(system, ringId).MiddleRegionId);
    Assert.Equal(new[] { beside }, RegionIn(system, UiId).Arrangements);
  }

  [Fact]
  public void AddSubRegion_GoesLastWithNoShape()
  {
    // Given
    SoftwareSystem system = ShopDividedInThree();
    system.MoveSubRegion(ItemId.Parse("part-1"), ItemId.Parse("part-3"), SystemLevel);

    // When
    system.AddSubRegion(new Region(ItemId.Parse("new"), "new", Pink, SystemLevel) { ParentId = DomainId, Shape = RegionShape.Oval });

    // Then
    Region added = RegionIn(system, ItemId.Parse("new"));
    Assert.True(added.IsSubRegion);
    Assert.Null(added.Shape);
    Assert.Equal(added, new RegionDivision(system.Regions, DomainId).OrderOn(SystemLevel)[^1]);
  }

  [Fact]
  public void MakeSubRegion_ClearsItsShapeSizeAndSurrounding()
  {
    // Given
    SoftwareSystem system = ShopWithRing(out ItemId ringId);
    system.MoveToRegion(Into(DomainId, RegionItemFor(ringId)), SystemLevel, NoPlaces);
    system.SurroundRegion(UiId, ringId, SystemLevel, NoPlaces);
    system.ArrangeRegions(new[] { PlaceOf(ringId, new RegionArrangement(SystemLevel) { Size = new RegionSize(90, 90) }) });

    // When
    system.MakeSubRegion(ringId);

    // Then
    Region ring = RegionIn(system, ringId);
    Assert.True(ring.IsSubRegion);
    Assert.False(ring.IsHollow);
    Assert.Null(ring.Shape);
    Assert.Null(ring.MiddleRegionId);
    Assert.Empty(ring.Arrangements);
    Assert.Equal(DomainId, RegionIn(system, UiId).ParentId);
  }

  [Fact]
  public void MakeSubRegion_WithNothingAroundIt_Throws()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.MakeSubRegion(UiId));
    Assert.False(RegionIn(system, UiId).IsSubRegion);
  }

  [Fact]
  public void MoveSubRegion_ChangesOnlyThatOneOnThatLevel()
  {
    // Given
    SoftwareSystem system = ShopDividedInThree();
    List<Region> before = system.Regions.ToList();

    // When
    system.MoveSubRegion(ItemId.Parse("part-3"), ItemId.Parse("part-1"), SystemLevel);

    // Then
    RegionDivision division = new RegionDivision(system.Regions, DomainId);
    Assert.Equal(new[] { "part-1", "part-3", "part-2" }, division.OrderOn(SystemLevel).Select(region => region.Id.Value));
    Assert.Equal(new[] { "part-1", "part-2", "part-3" }, division.OrderOn(WorldLevel).Select(region => region.Id.Value));
    Assert.Equal("part-3", Assert.Single(system.Regions.Except(before)).Id.Value);
  }

  [Fact]
  public void MoveToRegion_ASubRegion_MakesItAnOrdinarySolidRectangle()
  {
    // Given
    SoftwareSystem system = ShopDividedInThree();
    ItemId partId = ItemId.Parse("part-2");
    system.ShareEqually(DomainId, null, SystemLevel);

    // When
    system.MoveToRegion(Into(UiId, RegionItemFor(partId)), SystemLevel, NoPlaces);

    // Then
    Region part = RegionIn(system, partId);
    Assert.False(part.IsSubRegion);
    Assert.False(part.IsHollow);
    Assert.Equal(RegionShape.Rectangle, part.Shape);
    Assert.Equal(UiId, part.ParentId);
    Assert.Empty(part.Arrangements);
  }

  [Fact]
  public void ResetRegions_ClearsThatLevelAndKeepsMiddlesAndSubRegions()
  {
    // Given
    SoftwareSystem system = ShopWithOnion(out ItemId ringId, out ItemId bandId);
    ItemId partId = ItemId.Parse("part");
    system.AddSubRegion(new Region(partId, "Part", Pink, SystemLevel) { ParentId = DomainId });
    RegionArrangement onWorld = new RegionArrangement(WorldLevel) { Center = new RegionSpot(1, 2) };
    system.ArrangeRegions(new[] { PlaceOf(ringId, onWorld), PlaceOf(partId, new RegionArrangement(SystemLevel) { Share = 0.5 }) });

    // When
    system.ResetRegions(SystemLevel, null);

    // Then
    Assert.All(system.Regions, region => Assert.DoesNotContain(region.Arrangements, arrangement => arrangement.Level == SystemLevel));
    Assert.Equal(new[] { onWorld }, RegionIn(system, ringId).Arrangements);
    Assert.Equal(bandId, RegionIn(system, ringId).MiddleRegionId);
    Assert.Equal(UiId, RegionIn(system, bandId).MiddleRegionId);
    Assert.True(RegionIn(system, partId).IsSubRegion);
  }

  [Fact]
  public void ResetRegions_OneThatsSurrounded_AlsoClearsTheMiddleItShares()
  {
    // Given
    SoftwareSystem system = ShopWithOnion(out ItemId ringId, out ItemId bandId);

    // When
    system.ResetRegions(SystemLevel, new[] { bandId });

    // Then
    Assert.Empty(RegionIn(system, bandId).Arrangements);
    Assert.Empty(RegionIn(system, ringId).Arrangements);
    Assert.Equal(30, Assert.Single(RegionIn(system, UiId).Arrangements).Rotation);
    Assert.Throws<DomainRuleException>(() => system.ResetRegions(SystemLevel, new[] { ItemId.Parse("nowhere") }));
  }

  [Fact]
  public void RenamingOrMovingANode_RePointsItsPlacementAndLevels()
  {
    // Given
    ItemId gateId = ItemId.Parse("gate");
    ItemId toolsId = ItemId.Parse("tools");
    ItemId salesId = ItemId.Parse("sales");
    ItemId webAppId = ItemId.Parse("web-app");
    ItemId bankId = ItemId.Parse("bank");
    SoftwareSystem system = ShopWithRegions();
    system.AddExternalSystem(gateId, "Gate", null);
    system.AddPackageGroup(toolsId, "Tools", null, new[] { "Json" }, null);
    RegionItem page = new RegionItem(CodeMoveSystems.WebOwner, CodeMoveSystems.Page);
    RegionItem[] items = { page, ItemFor(CodeMoveSystems.PayOwner), ItemFor(CodeOwner.ForExternalSystem(gateId)), ItemFor(CodeOwner.ForPackageGroup(toolsId)) };
    system.MoveToRegion(Into(UiId, items), MapLevelKey.ForComponent(CodeMoveSystems.OrdersId), NoPlaces);
    MapLevelKey[] levels =
    {
      MapLevelKey.ForComponent(CodeMoveSystems.OrdersId),
      MapLevelKey.ForBox(CodeMoveSystems.WebOwner, CodeMoveSystems.WebNamespace),
      MapLevelKey.ForBox(CodeMoveSystems.PayOwner, null),
      MapLevelKey.ForBox(CodeOwner.ForPackageGroup(toolsId), null),
    };
    system.ArrangeRegions(levels.Select(level => PlaceOf(UiId, new RegionArrangement(level) { Rotation = 30 })).ToList());

    // When
    system.EditComponent(CodeMoveSystems.OrdersId, salesId, "Sales", null);
    system.EditBuildUnit(salesId, CodeMoveSystems.WebId, webAppId, "Web App", null, null);
    system.MoveBuildUnit(CodeMoveSystems.BillingId, CodeMoveSystems.PayId, salesId);
    system.EditExternalSystem(gateId, bankId, "Bank", null);
    system.EditPackageGroup(toolsId, ItemId.Parse("formats"), "Formats", null);

    // Then
    CodeOwner webApp = CodeOwner.ForBuildUnit(salesId, webAppId);
    CodeOwner formats = CodeOwner.ForPackageGroup(ItemId.Parse("formats"));
    Region ui = RegionIn(system, UiId);
    Assert.Equal(
      new[]
      {
        PlacedNode.ForCode(webApp, CodeMoveSystems.Page),
        PlacedNode.ForBuildUnit(salesId, CodeMoveSystems.PayId),
        PlacedNode.ForExternalSystem(bankId),
        PlacedNode.ForPackageGroup(ItemId.Parse("formats")),
      },
      ui.Nodes);
    Assert.Equal(
      new[]
      {
        MapLevelKey.ForComponent(salesId),
        MapLevelKey.ForBox(webApp, CodeMoveSystems.WebNamespace),
        MapLevelKey.ForBox(CodeOwner.ForBuildUnit(salesId, CodeMoveSystems.PayId), null),
        MapLevelKey.ForBox(formats, null),
      },
      ui.Arrangements.Select(arrangement => arrangement.Level));
    Assert.Equal(MapLevelKey.ForComponent(salesId), ui.Home);
  }

  [Fact]
  public void MovingOrRenamingCodeInAPlan_RePointsItsPlacementAndLevels()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    RegionItem show = new RegionItem(CodeMoveSystems.WebOwner, CodeMoveSystems.Show);
    system.MoveToRegion(Into(UiId, show), MapLevelKey.ForBox(CodeMoveSystems.WebOwner, CodeMoveSystems.Page), NoPlaces);
    CodeKey screen = CodeKey.Parse("T:Web.Screen");

    // When
    system.EditPlannedCodeNode(CodeMoveSystems.WebOwner, CodeMoveSystems.Page, screen, "«class»", "Screen", null, new Dictionary<string, string>());
    system.MovePlannedCodeNode(CodeMoveSystems.WebOwner, screen, CodeMoveSystems.PayOwner, CodeMoveSystems.PayNamespace);

    // Then
    Region ui = RegionIn(system, UiId);
    Assert.Equal(new[] { PlacedNode.ForCode(CodeMoveSystems.PayOwner, CodeMoveSystems.Show) }, ui.Nodes);
    Assert.Equal(MapLevelKey.ForBox(CodeMoveSystems.PayOwner, screen), ui.Home);
  }

  [Fact]
  public void RemovingANode_DropsItsPlacementAndItsLevelsArrangements()
  {
    // Given
    ItemId gateId = ItemId.Parse("gate");
    ItemId toolsId = ItemId.Parse("tools");
    SoftwareSystem system = ShopWithRegions();
    system.AddExternalSystem(gateId, "Gate", null);
    system.AddPackageGroup(toolsId, "Tools", null, new[] { "Json" }, null);
    RegionItem page = new RegionItem(CodeMoveSystems.WebOwner, CodeMoveSystems.Page);
    RegionItem[] items = { page, ItemFor(CodeMoveSystems.PayOwner), ItemFor(CodeOwner.ForExternalSystem(gateId)), ItemFor(CodeOwner.ForPackageGroup(toolsId)) };
    system.MoveToRegion(Into(UiId, items), MapLevelKey.ForComponent(CodeMoveSystems.OrdersId), NoPlaces);
    RegionArrangement onSystem = new RegionArrangement(SystemLevel) { Rotation = 30 };
    MapLevelKey[] goneLevels =
    {
      MapLevelKey.ForComponent(CodeMoveSystems.OrdersId),
      MapLevelKey.ForBox(CodeMoveSystems.WebOwner, CodeMoveSystems.WebNamespace),
      MapLevelKey.ForBox(CodeMoveSystems.PayOwner, null),
      MapLevelKey.ForBox(CodeOwner.ForPackageGroup(toolsId), null),
    };
    system.ArrangeRegions(goneLevels.Select(level => onSystem with { Level = level }).Append(onSystem).Select(arrangement => PlaceOf(UiId, arrangement)).ToList());

    // When
    system.RemoveComponent(CodeMoveSystems.OrdersId);
    system.RemoveBuildUnit(CodeMoveSystems.BillingId, CodeMoveSystems.PayId);
    system.RemoveExternalSystem(gateId);
    system.RemovePackageGroup(toolsId);

    // Then
    Region ui = RegionIn(system, UiId);
    Assert.Empty(ui.Nodes);
    Assert.Equal(new[] { onSystem }, ui.Arrangements);
    Assert.Equal(SystemLevel, ui.Home);
  }

  private static RegionPlace PlaceOf(ItemId id, RegionArrangement arrangement) => new RegionPlace(id, arrangement);

  private static SoftwareSystem ShopWithRing(out ItemId ringId)
  {
    SoftwareSystem system = ShopWithRegions();
    ringId = ItemId.Parse("ring");
    system.AddRegion(new Region(ringId, "ring", Pink, SystemLevel) { Shape = RegionShape.Circle, IsHollow = true });
    return system;
  }

  private static SoftwareSystem ShopDividedInThree()
  {
    SoftwareSystem system = ShopWithRegions();
    foreach (string id in new[] { "part-1", "part-2", "part-3" })
    {
      system.AddSubRegion(new Region(ItemId.Parse(id), id, Pink, SystemLevel) { ParentId = DomainId });
    }

    return system;
  }

  [Fact]
  public void EditRegion_WithANewId_KeepsPlacementsNestingMiddlesAndConnections()
  {
    // Given
    SoftwareSystem system = ShopWithRing(out ItemId ringId);
    ItemId hoopId = ItemId.Parse("hoop");
    MapLevelKey insideRing = MapLevelKey.ForBox(CodeOwner.ForRegion(ringId), null);
    system.MoveToRegion(Into(ringId, ItemFor(CodeMoveSystems.WebOwner), RegionItemFor(DomainId)), SystemLevel, NoPlaces);
    system.SurroundRegion(UiId, ringId, SystemLevel, NoPlaces);
    system.AddIntegration(DependsOn(ringId, OrdersId));
    system.ArrangeRegions(new[] { new RegionPlace(DomainId, new RegionArrangement(insideRing) { Center = new RegionSpot(1, 2) }) });

    // When
    system.EditRegion(ringId, hoopId, "Hoop", "Around", RegionShape.Oval, true, Pink);

    // Then
    Region hoop = RegionIn(system, hoopId);
    Assert.Equal(("Hoop", "Around", RegionShape.Oval), (hoop.Name, hoop.Description, hoop.Shape));
    Assert.Single(hoop.Nodes);
    Assert.Equal(UiId, hoop.MiddleRegionId);
    Assert.Equal(hoopId, RegionIn(system, DomainId).ParentId);
    Assert.Equal(MapLevelKey.ForBox(CodeOwner.ForRegion(hoopId), null), Assert.Single(RegionIn(system, DomainId).Arrangements).Level);
    Assert.Contains(DependsOn(hoopId, OrdersId), system.Integrations);
    Assert.DoesNotContain(system.Regions, region => region.Id == ringId);
  }

  [Fact]
  public void EditRegion_MadeSolid_LetsGoOfWhatItSurrounds()
  {
    // Given
    SoftwareSystem system = ShopWithRing(out ItemId ringId);
    RegionSize middle = new RegionSize(80, 60);
    system.SurroundRegion(UiId, ringId, SystemLevel, NoPlaces);
    system.ArrangeRegions(new[] { PlaceOf(ringId, new RegionArrangement(SystemLevel) { Rotation = 30, MiddleSize = middle }) });

    // When
    system.EditRegion(ringId, ringId, "ring", null, RegionShape.Circle, false, Pink);

    // Then
    Region ring = RegionIn(system, ringId);
    Assert.False(ring.IsHollow);
    Assert.Null(ring.MiddleRegionId);
    Assert.Equal(new[] { new RegionArrangement(SystemLevel) { Rotation = 30 } }, ring.Arrangements);
    Assert.Equal(new[] { new RegionArrangement(SystemLevel) { Size = middle } }, RegionIn(system, UiId).Arrangements);
  }

  [Fact]
  public void EditRegion_ThatBreaksARule_ThrowsAndChangesNothing()
  {
    // Given
    SoftwareSystem system = ShopDividedInThree();
    ItemId partId = ItemId.Parse("part-1");
    List<Region> before = system.Regions.ToList();

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.EditRegion(UiId, DomainId, "ui", null, RegionShape.Oval, false, Pink));
    Assert.Throws<DomainRuleException>(() => system.EditRegion(UiId, UiId, "DOMAIN", null, RegionShape.Oval, false, Pink));
    Assert.Throws<DomainRuleException>(() => system.EditRegion(UiId, UiId, "ui", null, null, false, Pink));
    Assert.Throws<DomainRuleException>(() => system.EditRegion(partId, partId, "part-1", null, RegionShape.Oval, false, Pink));
    Assert.Throws<DomainRuleException>(() => system.EditRegion(partId, partId, "part-1", null, null, true, Pink));
    Assert.Equal(before, system.Regions);
  }

  [Fact]
  public void RemoveRegion_RemovesNestedRegionsAndGivesTheirNodesToTheRegionAround()
  {
    // Given
    SoftwareSystem system = ShopWithRing(out ItemId ringId);
    system.MoveToRegion(Into(OrdersId, RegionItemFor(DomainId)), SystemLevel, NoPlaces);
    system.MoveToRegion(Into(DomainId, RegionItemFor(ringId)), SystemLevel, NoPlaces);
    system.MoveToRegion(Into(ringId, ItemFor(CodeMoveSystems.WebOwner)), SystemLevel, NoPlaces);
    system.AddIntegration(DependsOn(UiId, ringId));

    // When
    system.RemoveRegion(DomainId);

    // Then
    Assert.Equal(new[] { UiId, OrdersId }, system.Regions.Select(region => region.Id));
    Assert.Equal(PlacedNode.ForBuildUnit(CodeMoveSystems.OrdersId, CodeMoveSystems.WebId), Assert.Single(RegionIn(system, OrdersId).Nodes));
    Assert.DoesNotContain(system.Integrations, link => link.Source.Kind == ItemKind.Region);

    system.RemoveRegion(OrdersId);
    Assert.Equal(UiId, Assert.Single(system.Regions).Id);
    Assert.Empty(system.Regions[0].Nodes);
  }

  [Fact]
  public void RemoveRegion_AMiddleLayer_MakesTheOuterSurroundTheInner()
  {
    // Given
    SoftwareSystem system = ShopWithOnion(out ItemId ringId, out ItemId bandId);

    // When
    system.RemoveRegion(bandId);

    // Then
    Region ring = RegionIn(system, ringId);
    Assert.Equal(UiId, ring.MiddleRegionId);
    Assert.Equal(new RegionSize(40, 30), Assert.Single(ring.Arrangements).MiddleSize);
    Assert.Equal(new[] { new RegionArrangement(SystemLevel) { Rotation = 50 } }, RegionIn(system, UiId).Arrangements);
  }

  [Fact]
  public void RemoveRegion_TheOutermostLayer_LeavesTheInnerAtTheSameCenter()
  {
    // Given
    SoftwareSystem system = ShopWithOnion(out ItemId ringId, out ItemId bandId);
    system.MoveToRegion(Into(DomainId, RegionItemFor(ringId)), SystemLevel, NoPlaces);
    RegionArrangement ring = new RegionArrangement(SystemLevel) { Center = new RegionSpot(7, 8), Rotation = 15, MiddleSize = new RegionSize(80, 60) };
    system.ArrangeRegions(new[] { PlaceOf(ringId, ring) });

    // When
    system.RemoveRegion(ringId);

    // Then
    Region band = RegionIn(system, bandId);
    RegionArrangement expected = new RegionArrangement(SystemLevel)
    {
      Center = new RegionSpot(7, 8),
      Rotation = 35,
      Size = new RegionSize(80, 60),
      MiddleSize = new RegionSize(40, 30),
    };
    Assert.Equal(DomainId, band.ParentId);
    Assert.Equal(UiId, band.MiddleRegionId);
    Assert.Equal(new[] { expected }, band.Arrangements);
  }

  [Fact]
  public void RemoveRegion_WhoseOwnLevelWasUsed_MovesWhatWasThereToItsHome()
  {
    // Given
    SoftwareSystem system = ShopWithRegions();
    MapLevelKey insideDomain = MapLevelKey.ForBox(CodeOwner.ForRegion(DomainId), null);
    system.MoveToRegion(Into(DomainId, RegionItemFor(UiId)), insideDomain, NoPlaces);
    system.MoveToRegion(Into(null, RegionItemFor(UiId)), insideDomain, new[] { new RegionPlace(UiId, new RegionArrangement(insideDomain) { Rotation = 30 }) });
    system.MoveToRegion(Into(OrdersId, RegionItemFor(DomainId)), WorldLevel, NoPlaces);

    // When
    system.RemoveRegion(DomainId);

    // Then
    Assert.Equal(WorldLevel, RegionIn(system, UiId).Home);
    Assert.Empty(RegionIn(system, UiId).Arrangements);
  }

  // Three layers: ring around band around ui. The band is turned 20 degrees in the ring, and ui 30 in the band.
  private static SoftwareSystem ShopWithOnion(out ItemId ringId, out ItemId bandId)
  {
    SoftwareSystem system = ShopWithRing(out ringId);
    bandId = ItemId.Parse("band");
    system.AddRegion(new Region(bandId, "band", Pink, SystemLevel) { Shape = RegionShape.Circle, IsHollow = true });
    system.SurroundRegion(UiId, bandId, SystemLevel, NoPlaces);
    system.SurroundRegion(bandId, ringId, SystemLevel, NoPlaces);
    system.ArrangeRegions(new[]
    {
      PlaceOf(ringId, new RegionArrangement(SystemLevel) { MiddleSize = new RegionSize(80, 60) }),
      PlaceOf(bandId, new RegionArrangement(SystemLevel) { Rotation = 20, MiddleSize = new RegionSize(40, 30) }),
      PlaceOf(UiId, new RegionArrangement(SystemLevel) { Rotation = 30 }),
    });
    return system;
  }
}
