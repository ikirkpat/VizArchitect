using System.Text.Json;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonSystemFolderStoreRegionTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId BankId = ItemId.Parse("bank");
  private static readonly ItemId DomainId = ItemId.Parse("domain");
  private static readonly ItemId OuterId = ItemId.Parse("outer");
  private static readonly RegionColor Pink = RegionColor.Parse("#F8BBD0");

  [Fact]
  public async Task SaveThenLoad_KeepsEveryFieldOfARegion()
  {
    // Given
    using TempFolder temp = new TempFolder();
    CodeOwner api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
    PlacedNode[] nodes =
    {
      PlacedNode.ForComponent(OrdersId),
      PlacedNode.ForExternalSystem(BankId),
      PlacedNode.ForPackage("Serilog"),
      PlacedNode.ForPackageGroup(ItemId.Parse("logging")),
      PlacedNode.ForCode(CodeOwner.ForPackage("nlog@5.2.0"), CodeKey.Parse("T:NLog.Logger")),
    };
    PlacedNode[] partNodes = { PlacedNode.ForBuildUnit(OrdersId, ApiId), PlacedNode.ForCode(api, CodeKey.Parse("T:Shop.Order")) };
    RegionArrangement[] arrangements =
    {
      new RegionArrangement(MapLevelKey.ForWorld()) { Center = new RegionSpot(12.5, -40) },
      new RegionArrangement(MapLevelKey.ForSystem()) { Rotation = 45, Size = new RegionSize(600, 400), MiddleSize = new RegionSize(200, 100) },
      new RegionArrangement(MapLevelKey.ForComponent(OrdersId)) { Rotation = 10 },
      new RegionArrangement(MapLevelKey.ForBox(api, CodeKey.Parse("N:Shop"))) { Rotation = 20 },
      new RegionArrangement(MapLevelKey.ForBox(CodeOwner.ForPackageGroup(ItemId.Parse("logging")), null)) { Rotation = 30 },
    };
    Region outer = RegionNamed(OuterId, "Outer") with
    {
      Description = "The ring",
      Shape = RegionShape.Octagon,
      IsHollow = true,
      MiddleRegionId = DomainId,
      Nodes = nodes,
      Arrangements = arrangements,
    };
    Region domain = RegionNamed(DomainId, "Domain") with { Home = MapLevelKey.ForBox(CodeOwner.ForRegion(OuterId), null) };
    MapLevelKey world = MapLevelKey.ForWorld();
    Region part = new Region(ItemId.Parse("part"), "Part", Pink, world)
    {
      ParentId = OuterId,
      SubRegionNumber = 3,
      Nodes = partNodes,
      Arrangements = new[] { new RegionArrangement(world) { Place = 1.5, Share = 0.25 } },
    };
    SoftwareSystem system = ShopWith(outer, domain, part);

    // When
    SoftwareSystem loaded = await SaveAndLoad(system, temp.Places);

    // Then
    Assert.Equal(3, loaded.Regions.Count);
    foreach (Region saved in system.Regions)
    {
      Region region = loaded.Regions.Single(candidate => candidate.Id == saved.Id);
      Assert.Equal(saved.Nodes, region.Nodes);
      Assert.Equal(saved.Arrangements, region.Arrangements);
      Assert.Equal(saved, region with { Nodes = saved.Nodes, Arrangements = saved.Arrangements });
    }

    string text = File.ReadAllText(temp.PathOf("regions/outer.json"));
    Assert.Contains("\n  \"", text);
    using JsonDocument systemFile = JsonDocument.Parse(File.ReadAllText(temp.PathOf("shop.vas")));
    Assert.Equal(12, systemFile.RootElement.GetProperty("formatVersion").GetInt32());
  }

  [Fact]
  public async Task Save_WithCodeArtifactsOnThisMachine_StillPutsRegionsInTheSystemFolder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    using TempFolder artifacts = new TempFolder();
    SystemPlaces places = SystemPlaces.Apart(temp.Path, artifacts.Path);
    SoftwareSystem system = ShopWith(RegionNamed(DomainId, "Domain"));

    // When
    SoftwareSystem loaded = await SaveAndLoad(system, places);

    // Then
    Assert.Single(loaded.Regions);
    Assert.True(File.Exists(temp.PathOf("regions/domain.json")));
    Assert.False(Directory.Exists(artifacts.PathOf("regions")));
  }

  [Fact]
  public async Task Save_WithARegionRemoved_DeletesItsFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    await SaveAndLoad(ShopWith(RegionNamed(DomainId, "Domain")), temp.Places);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(ShopWith(), temp.Places, Array.Empty<ItemRef>(), new[] { ItemRef.ForRegion(DomainId) });

    // Then
    Assert.False(File.Exists(temp.PathOf("regions/domain.json")));
  }

  [Fact]
  public async Task Load_AVersion11Folder_OpensWithNoRegions()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("shop.vas"), """{ "formatVersion": 11, "id": "shop", "name": "Shop" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Empty(loaded.Regions);
  }

  [Fact]
  public async Task Load_WithAPlacedCodeItemThatIsntHere_KeepsThePlacement()
  {
    // Given
    using TempFolder temp = new TempFolder();
    PlacedNode missingType = PlacedNode.ForCode(CodeOwner.ForBuildUnit(OrdersId, ApiId), CodeKey.Parse("T:Gone"));
    PlacedNode missingPackage = PlacedNode.ForPackage("Gone");
    SoftwareSystem system = ShopWith(RegionNamed(DomainId, "Domain") with { Nodes = new[] { missingType, missingPackage } });

    // When
    SoftwareSystem loaded = await SaveAndLoad(system, temp.Places);

    // Then
    Assert.Equal(new[] { missingType, missingPackage }, Assert.Single(loaded.Regions).Nodes);
  }

  [Theory]
  [InlineData(""" "nodes": [{ "kind": "component", "componentId": "gone" }] """)]
  [InlineData(""" "nodes": [{ "kind": "buildUnit", "componentId": "orders", "buildUnitId": "gone" }] """)]
  [InlineData(""" "nodes": [{ "kind": "externalSystem", "id": "gone" }] """)]
  [InlineData(""" "parent": "gone" """)]
  [InlineData(""" "hollow": true, "middle": "gone" """)]
  public async Task Load_NamingAMissingComponentParentOrMiddle_ThrowsNamingTheFile(string fields)
  {
    await AssertRefusesNaming("bad.json", ("bad", fields));
  }

  [Theory]
  [InlineData(""" "parent": "one" """, """ "parent": "bad" """)]
  [InlineData(""" "hollow": true, "middle": "one" """, """ "hollow": true, "middle": "bad" """)]
  [InlineData(""" "hollow": true, "middle": "one", "parent": "one" """, "")]
  public async Task Load_NestedOrSurroundedInACircle_ThrowsNamingTheFile(string badFields, string oneFields)
  {
    await AssertRefusesNaming("bad.json", ("bad", badFields), ("one", oneFields));
  }

  [Theory]
  [InlineData(""" "nodes": [{ "kind": "component", "componentId": "orders" }] """)]
  [InlineData(""" "hollow": true, "middle": "middle" """)]
  public async Task Load_WithANodeOrMiddleRegionInTwoRegions_ThrowsNamingTheFile(string fields)
  {
    await AssertRefusesNaming("two.json", ("middle", ""), ("one", fields), ("two", fields));
  }

  [Theory]
  [InlineData(""" "middle": "one" """)]
  [InlineData(""" "subRegionNumber": 1 """)]
  [InlineData(""" "subRegionNumber": 1, "parent": "one", "hollow": true """)]
  public async Task Load_WithAMiddleOnASolidRegionOrABadSubRegion_ThrowsNamingTheFile(string fields)
  {
    await AssertRefusesNaming("bad.json", ("bad", fields), ("one", ""));
  }

  [Theory]
  [InlineData("other", "domain", "#F8BBD0")]
  [InlineData("domain", "domain", "pink")]
  public async Task Load_AMisnamedFileOrABadColor_ThrowsNamingTheFile(string fileName, string id, string color)
  {
    // Given
    using TempFolder temp = new TempFolder();
    await SaveAndLoad(ShopWith(), temp.Places);
    string json = $$"""{ "id": "{{id}}", "name": "Domain", "color": "{{color}}", "shape": "circle", "home": {} }""";
    File.WriteAllText(temp.PathOf($"regions/{fileName}.json"), json);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains($"{fileName}.json", exception.Message);
  }

  [Fact]
  public async Task Load_WithTwoSubRegionsInTheSamePlace_Opens()
  {
    // Given
    using TempFolder temp = new TempFolder();
    MapLevelKey level = MapLevelKey.ForSystem();
    RegionArrangement samePlace = new RegionArrangement(level) { Place = 1 };
    Region first = new Region(ItemId.Parse("first"), "First", Pink, level) { ParentId = DomainId, SubRegionNumber = 1, Arrangements = new[] { samePlace } };
    Region second = first with { Id = ItemId.Parse("second"), Name = "Second" };

    // When
    SoftwareSystem loaded = await SaveAndLoad(ShopWith(RegionNamed(DomainId, "Domain"), first, second), temp.Places);

    // Then
    Assert.Equal(2, loaded.Regions.Count(region => region.IsSubRegion));
  }

  [Fact]
  public async Task SaveThenLoad_KeepsRegionConnections()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWith(RegionNamed(OuterId, "Outer"), RegionNamed(DomainId, "Domain"));
    Integration dependsOn = new Integration(
      LinkEnd.ForRegion(OuterId),
      IntegrationCatalog.DependentRegionId,
      LinkEnd.ForRegion(DomainId),
      IntegrationCatalog.NeededRegionId,
      IntegrationCatalog.DependsOnId);
    Integration callsBack = new Integration(
      LinkEnd.ForRegion(DomainId),
      IntegrationCatalog.CallingRegionId,
      LinkEnd.ForRegion(OuterId),
      IntegrationCatalog.CalledRegionId,
      IntegrationCatalog.ResultsInCallsToId);
    system.AddIntegration(dependsOn);
    system.AddIntegration(callsBack);

    // When
    SoftwareSystem loaded = await SaveAndLoad(system, temp.Places);

    // Then
    Assert.Equal(new[] { callsBack, dependsOn }, loaded.Integrations);
    using JsonDocument outerFile = JsonDocument.Parse(File.ReadAllText(temp.PathOf("regions/outer.json")));
    JsonElement saved = Assert.Single(outerFile.RootElement.GetProperty("integrations").EnumerateArray());
    Assert.Equal("domain", saved.GetProperty("targetRegion").GetString());
  }

  [Fact]
  public async Task Load_AConnectionToARegionThatIsntThere_ThrowsNamingTheFile()
  {
    string link = """ "integrations": [ { "sourcePoint": "dependent-region", "targetRegion": "gone", "targetPoint": "needed-region", "pattern": "depends-on" } ]""";
    await AssertRefusesNaming("ui.json", ("ui", link));
  }

  private static async Task AssertRefusesNaming(string fileName, params (string Id, string Fields)[] regions)
  {
    // Given
    using TempFolder temp = new TempFolder();
    await SaveAndLoad(ShopWith(), temp.Places);
    foreach ((string id, string fields) in regions)
    {
      string more = string.IsNullOrWhiteSpace(fields) ? "" : "," + fields;
      string json = $$"""{ "id": "{{id}}", "name": "{{id}}", "color": "#F8BBD0", "shape": "circle", "home": {}{{more}} }""";
      File.WriteAllText(temp.PathOf($"regions/{id}.json"), json);
    }

    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains(fileName, exception.Message);
  }

  private static async Task<SoftwareSystem> SaveAndLoad(SoftwareSystem system, SystemPlaces places)
  {
    List<ItemRef> files = new List<ItemRef>
    {
      ItemRef.TheSystem,
      ItemRef.ForComponent(OrdersId),
      ItemRef.ForBuildUnit(OrdersId, ApiId),
      ItemRef.ForExternalSystem(BankId),
    };
    files.AddRange(system.Regions.Select(region => ItemRef.ForRegion(region.Id)));
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, places, files, Array.Empty<ItemRef>());

    return await store.Load(places);
  }

  private static SoftwareSystem ShopWith(params Region[] regions)
  {
    BuildUnit api = new BuildUnit(ApiId, "API", null, null, OrdersId);
    Component orders = new Component(OrdersId, "Orders", null, ShopId, new[] { api });
    ExternalSystem bank = new ExternalSystem(BankId, "Bank", null, ShopId);

    return SoftwareSystem.Restore(ShopId, "Shop", null, null, null, new[] { orders }, externalSystems: new[] { bank }, regions: regions);
  }

  private static Region RegionNamed(ItemId id, string name)
  {
    return new Region(id, name, Pink, MapLevelKey.ForSystem()) { Shape = RegionShape.Circle };
  }
}
