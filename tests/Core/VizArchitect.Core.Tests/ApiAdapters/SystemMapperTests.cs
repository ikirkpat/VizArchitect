using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Core.Tests.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.Planning.OverlayMergeTests;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class SystemMapperTests
{
  private static readonly IReadOnlyCollection<BuildUnitKey> NoMarks = Array.Empty<BuildUnitKey>();
  private static readonly NaturalGroupings NoLanguages = new NaturalGroupings(Array.Empty<FakeCodeAdapter>());
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [Fact]
  public void ToRef_ARegionOrSystemOwner_NamesItAndComesBackTheSame()
  {
    // Given
    ItemId id = ItemId.Parse("domain");
    CodeOwner[] owners = { CodeOwner.ForRegion(id), CodeOwner.ForExternalSystem(id), CodeOwner.ForSystem(id) };

    // When
    List<CodeOwnerRef> refs = owners.Select(SystemMapper.ToRef).ToList();

    // Then
    Assert.Equal(new[] { CodeOwnerRef.ForRegion(id), CodeOwnerRef.ForExternalSystem(id), CodeOwnerRef.ForSystem(id) }, refs);
    Assert.Equal(owners, refs.Select(SystemMapper.ToDomain));
    Assert.Equal(LinkEnd.ForRegion(id), SystemMapper.ToDomain(LinkEndRef.ForRegion(id)));
    Assert.Equal(MapLevelKey.ForWorld(), SystemMapper.ToHome(CodeScopeRef.ForWorld()));
  }

  [Fact]
  public void ToDto_GivesStartingGrouping()
  {
    // Given
    FakeCodeAdapter folderLanguage = FakeCodeAdapter.FolderLanguage();
    NaturalGroupings groupings = new NaturalGroupings(new[] { folderLanguage });
    SoftwareSystem system = NaturalGroupingsTests.SystemWithApi(FakeCodeAdapter.FolderLanguageId);

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, groupings);

    // Then
    Assert.Equal(CodeGrouping.Folder, dto.StartingGrouping);
  }

  [Fact]
  public void ToDto_UnderAPlan_FillsPlanStatusOnEveryItem()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(ShopWithALink(), PlanWith(
      PlanEntry.For(Core.Planning.PlanItemRef.ForComponent(BillingId), PlanEntryChange.Changed, Fields((PlanFields.Name, "Payments"))),
      PlanEntry.For(Core.Planning.PlanItemRef.ForComponent(OrdersId), PlanEntryChange.Removed, Fields()),
      PlanEntry.For(Core.Planning.PlanItemRef.ForExternalSystem(ItemId.Parse("bank")), PlanEntryChange.Added, Fields((PlanFields.Name, "Bank")))));

    // When
    SystemDto dto = SystemMapper.ToDto(planned.Shown, NoMarks, NoLanguages, planned);

    // Then
    Assert.Equal(new[] { PlanStatus.Modified }, dto.PlanStatus?.Statuses);
    ComponentDto billing = dto.Components.Single(component => component.Id == BillingId);
    ComponentDto orders = dto.Components.Single(component => component.Id == OrdersId);
    Assert.Equal(new[] { PlanStatus.Renamed }, billing.PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, Assert.Single(billing.BuildUnits).PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.Removed }, orders.PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.Removed }, Assert.Single(orders.BuildUnits).PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.Removed }, Assert.Single(dto.Integrations).PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.New }, Assert.Single(dto.ExternalSystems).PlanStatus?.Statuses);
  }

  [Fact]
  public void ToDto_UnderAPlan_MarksTheTargetOfAPlannedLinkOutsidePrimaryDiffs()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddExternalSystem(ItemId.Parse("bank"), "Bank", null);
    Integration callsBank = new Integration(
      LinkEnd.ForSystem(ItemId.Parse("shop")),
      IntegrationCatalog.SystemDependencyId,
      LinkEnd.ForExternalSystem(ItemId.Parse("bank")),
      IntegrationCatalog.SystemDependencyTargetId,
      IntegrationCatalog.CallsOutToId);

    PlanEntry addLink = PlanEntry.For(Core.Planning.PlanItemRef.ForLink(callsBank), PlanEntryChange.Added, Fields());
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(addLink));

    // When
    SystemDto dto = SystemMapper.ToDto(planned.Shown, NoMarks, NoLanguages, planned);

    // Then
    ExternalSystemDto bank = Assert.Single(dto.ExternalSystems);
    Assert.False(bank.DiffMarks.Outside);
    Assert.True(bank.DiffMarks.OutsidePrimary);
    Assert.False(dto.DiffMarks.OutsidePrimary);
  }

  [Fact]
  public void ToDto_UnderAPlan_MarksExternalSystemsOutsideTheDiffs()
  {
    // Given
    SoftwareSystem system = ShopWithALink();
    system.AddExternalSystem(ItemId.Parse("mail"), "Mail", null);
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(
      PlanEntry.For(Core.Planning.PlanItemRef.ForExternalSystem(ItemId.Parse("bank")), PlanEntryChange.Added, Fields((PlanFields.Name, "Bank")))));

    // When
    SystemDto dto = SystemMapper.ToDto(planned.Shown, NoMarks, NoLanguages, planned);

    // Then
    ExternalSystemDto bank = dto.ExternalSystems.Single(external => external.Name == "Bank");
    ExternalSystemDto mail = dto.ExternalSystems.Single(external => external.Name == "Mail");
    Assert.False(bank.DiffMarks.Outside);
    Assert.True(mail.DiffMarks.Outside);
  }

  [Fact]
  public void ToDto_UnderAPlan_MarksAnExternalSystemJoinedOnlyByARemovedLinkOutsideLessRemoved()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddExternalSystem(ItemId.Parse("bank"), "Bank", null);
    Integration callsBank = new Integration(
      LinkEnd.ForSystem(ItemId.Parse("shop")),
      IntegrationCatalog.SystemDependencyId,
      LinkEnd.ForExternalSystem(ItemId.Parse("bank")),
      IntegrationCatalog.SystemDependencyTargetId,
      IntegrationCatalog.CallsOutToId);

    system.AddIntegration(callsBank);
    PlanEntry describeShop = PlanEntry.For(Core.Planning.PlanItemRef.ForSystem(ItemId.Parse("shop")), PlanEntryChange.Changed, Fields((PlanFields.Description, "Sells things")));
    PlanEntry removeLink = PlanEntry.For(Core.Planning.PlanItemRef.ForLink(callsBank), PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(system, PlanWith(describeShop, removeLink));

    // When
    SystemDto dto = SystemMapper.ToDto(planned.Shown, NoMarks, NoLanguages, planned);

    // Then
    ExternalSystemDto bank = Assert.Single(dto.ExternalSystems);
    Assert.False(bank.DiffMarks.Outside);
    Assert.True(bank.DiffMarks.OutsideLessRemoved);
    Assert.False(dto.DiffMarks.OutsideLessRemoved);
  }

  [Fact]
  public void ToDto_AFlaggedItem_HasItsProblem()
  {
    // Given
    PlannedSystem planned = OverlayMerge.Build(ShopWithALink(), PlanWith(
      PlanEntry.For(Core.Planning.PlanItemRef.ForComponent(BillingId), PlanEntryChange.Changed, Fields((PlanFields.Name, "Orders")))));

    // When
    SystemDto dto = SystemMapper.ToDto(planned.Shown, NoMarks, NoLanguages, planned);

    // Then
    string reason = Assert.Single(planned.Flags).Reason;
    ComponentDto billing = dto.Components.Single(component => component.Id == BillingId);
    Assert.Equal(reason, billing.PlanStatus?.Problem);
    Assert.Null(dto.Components.Single(component => component.Id == OrdersId).PlanStatus?.Problem);
  }

  [Fact]
  public void ToDto_WithNoPlan_LeavesPlanStatusNull()
  {
    // Given
    SoftwareSystem system = ShopWithALink();

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, NoLanguages);

    // Then
    Assert.Null(dto.PlanStatus);
    Assert.All(dto.Components, component => Assert.Null(component.PlanStatus));
    Assert.All(dto.Components.SelectMany(component => component.BuildUnits), buildUnit => Assert.Null(buildUnit.PlanStatus));
    Assert.Null(Assert.Single(dto.Integrations).PlanStatus);
  }

  [Fact]
  public void ToDto_MapsRegionsWithTheirLevelsAndPlacements()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId ringId = ItemId.Parse("ring");
    ItemId coreId = ItemId.Parse("core");
    RegionColor pink = RegionColor.Parse("#F8BBD0");
    MapLevelKey level = MapLevelKey.ForComponent(ordersId);
    Component orders = new Component(ordersId, "Orders", null, systemId, Array.Empty<BuildUnit>());
    CodeOwner missingUnit = CodeOwner.ForBuildUnit(ordersId, ItemId.Parse("api"));
    CodeKey missingKey = CodeKey.Parse("T:Gone");
    Region outside = new Region(ItemId.Parse("outside"), "Outside", pink, level) { Shape = RegionShape.Rectangle };
    Region ring = new Region(ringId, "Ring", pink, level)
    {
      Shape = RegionShape.Octagon,
      IsHollow = true,
      ParentId = outside.Id,
      MiddleRegionId = coreId,
      Nodes = new[] { PlacedNode.ForComponent(ordersId), PlacedNode.ForCode(missingUnit, missingKey) },
      Arrangements = new[] { new RegionArrangement(level) { Center = new RegionSpot(5, 6), MiddleSize = new RegionSize(70, 80) } },
    };
    Region core = new Region(coreId, "Core", pink, level) { Shape = RegionShape.Circle };
    SoftwareSystem system = SoftwareSystem.Restore(systemId, "Shop", null, null, null, new[] { orders }, regions: new[] { outside, ring, core });

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, NoLanguages);

    // Then
    RegionDto ringDto = dto.Regions[1];
    Assert.Equal((ringId, "Ring", RegionShape.Octagon, true, false, pink), (ringDto.Id, ringDto.Name, ringDto.Shape, ringDto.IsHollow, ringDto.IsSubRegion, ringDto.Color));
    Assert.Equal((outside.Id, coreId), (ringDto.ParentId, ringDto.MiddleRegionId));
    Assert.Equal((outside.Id, ringId), (dto.Regions[2].ParentId, dto.Regions[2].SurroundedById));

    CodeBoxRef ordersBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ordersId));
    CodeBoxRef missingBox = CodeBoxRef.ForNode(CodeOwnerRef.ForBuildUnit(ordersId, ItemId.Parse("api")), missingKey);
    Assert.Equal(new PlacementDto(ordersBox, "Orders", "«component»", ringId, "Ring", true), ringDto.Placements[0]);
    Assert.Equal(new PlacementDto(missingBox, "T:Gone", "", ringId, "Ring", false), ringDto.Placements[1]);

    RegionArrangementDto arrangement = new RegionArrangementDto(X: 5, Y: 6, MiddleWidth: 70, MiddleHeight: 80);
    Assert.Equal(new RegionPlacementOnLevelDto(CodeScopeRef.ForComponent(ordersId), arrangement, null), Assert.Single(ringDto.Levels));
  }

  [Fact]
  public void ToDto_ASubRegion_SaysItsPlaceAmongItsParentsOnEachLevel()
  {
    // Given
    RegionColor pink = RegionColor.Parse("#F8BBD0");
    MapLevelKey level = MapLevelKey.ForSystem();
    ItemId ringId = ItemId.Parse("ring");
    Region ring = new Region(ringId, "Ring", pink, level) { Shape = RegionShape.Circle };
    Region first = new Region(ItemId.Parse("first"), "First", pink, level)
    {
      ParentId = ringId,
      SubRegionNumber = 1,
      Arrangements = new[] { new RegionArrangement(level) { Place = 2 } },
    };
    Region second = new Region(ItemId.Parse("second"), "Second", pink, level)
    {
      ParentId = ringId,
      SubRegionNumber = 2,
      Arrangements = new[] { new RegionArrangement(level) { Place = 1 } },
    };
    SoftwareSystem system = SoftwareSystem.Restore(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<Component>(), regions: new[] { ring, first, second });

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, NoLanguages);

    // Then
    Assert.Equal(2, Assert.Single(dto.Regions[1].Levels).Order);
    Assert.Equal(1, Assert.Single(dto.Regions[2].Levels).Order);
  }

  [Fact]
  public void ToDto_CopiesTheSystemItsComponentsAndTheirBuildUnits()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    CodePath codePath = CodePath.Parse("src/Orders.Api");
    DateTimeOffset refreshedAt = new DateTimeOffset(2026, 11, 25, 9, 30, 0, TimeSpan.Zero);
    BuildUnit api = new BuildUnit(apiId, "Orders API", "Web API", codePath, ordersId);
    Component orders = new Component(ordersId, "Orders", "Takes orders", systemId, new[] { api });

    SoftwareSystem system = SoftwareSystem.Restore(
      systemId,
      "Shop",
      "Online store",
      "../code",
      refreshedAt,
      new[] { orders });

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, NoLanguages);

    // Then
    Assert.Equal(systemId, dto.Id);
    Assert.Equal("Shop", dto.Name);
    Assert.Equal("Online store", dto.Description);
    Assert.Equal("../code", dto.SharedCodeLocation);
    Assert.Equal(refreshedAt, dto.LastRefreshedAt);
    ComponentDto component = Assert.Single(dto.Components);
    Assert.Equal(ordersId, component.Id);
    Assert.Equal("Orders", component.Name);
    Assert.Equal("Takes orders", component.Description);
    BuildUnitDto buildUnit = Assert.Single(component.BuildUnits);
    Assert.Equal(apiId, buildUnit.Id);
    Assert.Equal("Orders API", buildUnit.Name);
    Assert.Equal("Web API", buildUnit.Description);
    Assert.Equal(codePath, buildUnit.CodePath);
    Assert.Equal(ordersId, buildUnit.ComponentId);
  }

  [Fact]
  public void ToDto_MapsExternalSystems()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    ItemId paymentsId = ItemId.Parse("payments");
    ExternalSystem payments = new ExternalSystem(paymentsId, "Payments", "Takes card payments", systemId);

    SoftwareSystem system = SoftwareSystem.Restore(
      systemId,
      "Shop",
      null,
      null,
      null,
      Array.Empty<Component>(),
      null,
      new[] { payments });

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, NoLanguages);

    // Then
    ExternalSystemDto external = Assert.Single(dto.ExternalSystems);
    Assert.Equal(new ExternalSystemDto(paymentsId, "Payments", "Takes card payments"), external);
  }

  [Fact]
  public void ToDto_MapsIntegrationsWithTheirPatternName()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId webId = ItemId.Parse("web");
    ItemId domainId = ItemId.Parse("domain");
    BuildUnit web = new BuildUnit(webId, "Web", null, null, ordersId);
    BuildUnit domain = new BuildUnit(domainId, "Domain", null, null, ordersId);
    Component orders = new Component(ordersId, "Orders", null, systemId, new[] { web, domain });

    Integration link = new Integration(
      LinkEnd.ForBuildUnit(ordersId, webId),
      IntegrationCatalog.PackageManagerId,
      LinkEnd.ForBuildUnit(ordersId, domainId),
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);

    SoftwareSystem system = SoftwareSystem.Restore(systemId, "Shop", null, null, null, new[] { orders }, new[] { link });

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, NoLanguages);

    // Then
    IntegrationDto integration = Assert.Single(dto.Integrations);
    LinkEndRef source = LinkEndRef.ForBuildUnit(ordersId, webId);
    LinkEndRef target = LinkEndRef.ForBuildUnit(ordersId, domainId);
    IntegrationRef expected = new IntegrationRef(
      source,
      IntegrationCatalog.PackageManagerId,
      target,
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);
    Assert.Equal(expected, integration.Link);
    Assert.Equal("package reference", integration.PatternName);
  }

  [Fact]
  public void IdChangeOf_EditSystemDetailsWithANewId_IsKindSystem()
  {
    // Given
    ItemId oldId = ItemId.Parse("shop");
    ItemId newId = ItemId.Parse("web-shop");
    SoftwareSystem system = new SoftwareSystem(oldId, "Shop", null);
    EditSystemDetailsChange change = new EditSystemDetailsChange(newId, "Shop", null);
    change.ApplyTo(system);

    // When
    ItemIdChange? idChange = SystemMapper.IdChangeOf(change);

    // Then
    Assert.Equal(new ItemIdChange(ItemKind.System, null, oldId, newId), idChange);
  }

  [Fact]
  public void IdChangeOf_EditExternalSystemWithANewId_IsKindExternalSystem()
  {
    // Given
    ItemId oldId = ItemId.Parse("payments");
    ItemId newId = ItemId.Parse("cards");
    EditExternalSystemChange change = new EditExternalSystemChange(oldId, newId, "Cards", null);

    // When
    ItemIdChange? idChange = SystemMapper.IdChangeOf(change);

    // Then
    Assert.Equal(new ItemIdChange(ItemKind.ExternalSystem, null, oldId, newId), idChange);
  }

  [Fact]
  public void IdChangeOf_AComponentIdChange_IsAComponentIdChange()
  {
    // Given
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-service");
    EditComponentChange change = new EditComponentChange(oldId, newId, "Orders service", null);

    // When
    ItemIdChange? idChange = SystemMapper.IdChangeOf(change);

    // Then
    Assert.Equal(new ItemIdChange(ItemKind.Component, null, oldId, newId), idChange);
  }

  [Fact]
  public void IdChangeOf_ABuildUnitIdChange_NamesItsComponent()
  {
    // Given
    ItemId ordersId = ItemId.Parse("orders");
    ItemId oldId = ItemId.Parse("api");
    ItemId newId = ItemId.Parse("web-api");
    EditBuildUnitChange change = new EditBuildUnitChange(ordersId, oldId, newId, "Web API", null, null);

    // When
    ItemIdChange? idChange = SystemMapper.IdChangeOf(change);

    // Then
    Assert.Equal(new ItemIdChange(ItemKind.BuildUnit, ordersId, oldId, newId), idChange);
  }

  [Fact]
  public void IdChangeOf_AnEditThatKeepsTheId_IsNull()
  {
    // Given
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    EditComponentChange componentEdit = new EditComponentChange(ordersId, ordersId, "Orders", "New description");
    EditBuildUnitChange buildUnitEdit = new EditBuildUnitChange(ordersId, apiId, apiId, "API", null, null);

    // When
    ItemIdChange? componentIdChange = SystemMapper.IdChangeOf(componentEdit);
    ItemIdChange? buildUnitIdChange = SystemMapper.IdChangeOf(buildUnitEdit);

    // Then
    Assert.Null(componentIdChange);
    Assert.Null(buildUnitIdChange);
  }

  [Fact]
  public void IdChangeOf_OtherChangesAndNull_AreNull()
  {
    // Given
    AddComponentChange add = new AddComponentChange(ItemId.Parse("orders"), "Orders", null);

    // When
    ItemIdChange? addIdChange = SystemMapper.IdChangeOf(add);
    ItemIdChange? noChange = SystemMapper.IdChangeOf(null);

    // Then
    Assert.Null(addIdChange);
    Assert.Null(noChange);
  }

  [Fact]
  public void ToDto_MapsLanguageAdapterId()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId csharp = ItemId.Parse("csharp");
    BuildUnit api = new BuildUnit(ItemId.Parse("api"), "Orders API", null, null, ordersId, csharp);
    Component orders = new Component(ordersId, "Orders", null, systemId, new[] { api });
    SoftwareSystem system = SoftwareSystem.Restore(systemId, "Shop", null, null, null, new[] { orders });

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, NoLanguages);

    // Then
    Assert.Equal(csharp, dto.Components[0].BuildUnits[0].LanguageAdapterId);
  }

  [Fact]
  public void ToDto_MapsCodeStatusAndMarks()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    ItemId coreId = ItemId.Parse("core");
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);
    system.AddComponent(ordersId, "Orders", null);
    system.AddBuildUnit(ordersId, apiId, "API", null, null);
    system.AddBuildUnit(ordersId, coreId, "Core", null, null);
    system.SetBuildUnitCode(ordersId, apiId, new BuildUnitCode(generatedAt, null, Array.Empty<CodeNode>(), Array.Empty<Integration>()));
    system.SetBuildUnitCodeProblem(ordersId, coreId, "Not restored.");
    BuildUnitKey[] marks = { new BuildUnitKey(ordersId, coreId) };

    // When
    SystemDto dto = SystemMapper.ToDto(system, marks, NoLanguages);

    // Then
    BuildUnitDto api = dto.Components[0].BuildUnits[0];
    BuildUnitDto core = dto.Components[0].BuildUnits[1];
    Assert.True(api.HasCode);
    Assert.Equal(generatedAt, api.LastGeneratedAt);
    Assert.False(api.IsMarkedNew);
    Assert.False(core.HasCode);
    Assert.Null(core.LastGeneratedAt);
    Assert.Equal("Not restored.", core.CodeProblem);
    Assert.True(core.IsMarkedNew);
  }

  [Fact]
  public void ToDto_MapsExternalPackages()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.SetExternalPackages(new[] { new ExternalPackage("System.Console", "10.0.0", true, Array.Empty<CodeNode>()) });

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, NoLanguages);

    // Then
    ExternalPackageDto package = Assert.Single(dto.ExternalPackages);
    Assert.Equal(new ExternalPackageDto("system.console@10.0.0", "System.Console", "10.0.0", true), package);
  }

  [Fact]
  public void ToDto_MapsIsFromCode()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    system.AddComponent(ordersId, "Orders", null);
    system.AddBuildUnit(ordersId, ItemId.Parse("api"), "API", null, null);
    system.AddBuildUnit(ordersId, ItemId.Parse("core"), "Core", null, null);
    LinkEnd api = LinkEnd.ForBuildUnit(ordersId, ItemId.Parse("api"));
    LinkEnd core = LinkEnd.ForBuildUnit(ordersId, ItemId.Parse("core"));
    system.ReplaceCodeSourceReferences(api, new[] { core });

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, NoLanguages);

    // Then
    Assert.True(Assert.Single(dto.Integrations).IsFromCode);
  }

  private static SoftwareSystem ShopWithALink()
  {
    SoftwareSystem system = Shop();
    system.AddBuildUnit(OrdersId, ItemId.Parse("api"), "API", null, null);
    LinkEnd api = LinkEnd.ForBuildUnit(OrdersId, ItemId.Parse("api"));
    LinkEnd core = LinkEnd.ForBuildUnit(BillingId, ItemId.Parse("core"));
    system.ReplaceCodeSourceReferences(api, new[] { core });
    return system;
  }

  [Fact]
  public void Map_GivesPackageGroupsAndEachPackagesGroupId()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.SetExternalPackages(new[]
    {
      new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()),
      new ExternalPackage("NLog", "5.2.0", false, Array.Empty<CodeNode>()),
    });
    ItemId loggingId = ItemId.Parse("logging");
    system.AddPackageGroup(loggingId, "Logging", "Log writers", new[] { "Serilog" }, null);

    // When
    SystemDto dto = SystemMapper.ToDto(system, NoMarks, NoLanguages);

    // Then
    PackageGroupDto group = Assert.Single(dto.PackageGroups);
    Assert.Equal(loggingId, group.Id);
    Assert.Equal("Logging", group.Name);
    Assert.Equal("Log writers", group.Description);
    Assert.Equal(new[] { "Serilog" }, group.PackageNames);
    Assert.Equal(loggingId, dto.ExternalPackages.Single(package => package.Name == "Serilog").GroupId);
    Assert.Null(dto.ExternalPackages.Single(package => package.Name == "NLog").GroupId);
  }
}
