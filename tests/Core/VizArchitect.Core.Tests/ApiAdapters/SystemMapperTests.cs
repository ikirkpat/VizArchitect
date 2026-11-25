using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class SystemMapperTests
{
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
    SystemDto dto = SystemMapper.ToDto(system);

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
      new BuildUnitRef(ordersId, webId),
      IntegrationCatalog.PackageManagerId,
      new BuildUnitRef(ordersId, domainId),
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);

    SoftwareSystem system = SoftwareSystem.Restore(systemId, "Shop", null, null, null, new[] { orders }, new[] { link });

    // When
    SystemDto dto = SystemMapper.ToDto(system);

    // Then
    IntegrationDto integration = Assert.Single(dto.Integrations);
    IntegrationRef expected = new IntegrationRef(
      ordersId,
      webId,
      IntegrationCatalog.PackageManagerId,
      ordersId,
      domainId,
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);
    Assert.Equal(expected, integration.Link);
    Assert.Equal("package reference", integration.PatternName);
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
}
