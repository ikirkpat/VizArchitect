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
    SystemDto dto = SystemMapper.ToDto(system);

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
    SystemDto dto = SystemMapper.ToDto(system);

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
    SystemDto dto = SystemMapper.ToDto(system);

    // Then
    Assert.Equal(csharp, dto.Components[0].BuildUnits[0].LanguageAdapterId);
  }
}
