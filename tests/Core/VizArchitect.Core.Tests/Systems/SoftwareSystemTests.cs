using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemTests
{
  [Fact]
  public void Constructor_KeepsIdNameAndDescription_WithNoComponentsAndNeverRefreshed()
  {
    // Given
    ItemId id = ItemId.Parse("shop");
    string name = "Shop";
    string description = "Online store";

    // When
    SoftwareSystem system = new SoftwareSystem(id, name, description);

    // Then
    Assert.Equal(id, system.Id);
    Assert.Equal(name, system.Name);
    Assert.Equal(description, system.Description);
    Assert.Empty(system.Components);
    Assert.Null(system.LastRefreshedAt);
    Assert.Null(system.SharedCodeLocation);
  }

  [Fact]
  public void Constructor_RejectsBlankName()
  {
    // Given
    ItemId id = ItemId.Parse("shop");

    // When / Then
    Assert.Throws<DomainRuleException>(() => new SoftwareSystem(id, " ", null));
  }

  [Fact]
  public void AddComponent_AddsAComponentOwnedByTheSystem()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders-api");

    // When
    system.AddComponent(componentId, "Orders API", "Takes orders");

    // Then
    Component component = Assert.Single(system.Components);
    Assert.Equal(componentId, component.Id);
    Assert.Equal("Orders API", component.Name);
    Assert.Equal("Takes orders", component.Description);
    Assert.Equal(system.Id, component.SystemId);
  }

  [Fact]
  public void AddComponent_RejectsAnIdAnotherComponentHas()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders-api");
    system.AddComponent(componentId, "Orders API", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddComponent(componentId, "Billing", null));
    Assert.Single(system.Components);
  }

  [Fact]
  public void AddComponent_RejectsANameMatchingAnotherIgnoringCapitalLetters()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(ItemId.Parse("orders-api"), "Orders API", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddComponent(ItemId.Parse("orders-2"), "orders api", null));
    Assert.Single(system.Components);
  }

  [Fact]
  public void EditComponent_ChangesItsIdNameAndDescription()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-api");
    system.AddComponent(oldId, "Orders", null);

    // When
    system.EditComponent(oldId, newId, "Orders API", "Takes orders");

    // Then
    Component component = Assert.Single(system.Components);
    Assert.Equal(newId, component.Id);
    Assert.Equal("Orders API", component.Name);
    Assert.Equal("Takes orders", component.Description);
  }

  [Fact]
  public void EditComponent_RejectsTheIdOrNameOfAnotherComponent()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    system.AddComponent(ordersId, "Orders", null);
    system.AddComponent(billingId, "Billing", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.EditComponent(ordersId, billingId, "Orders", null));
    Assert.Throws<DomainRuleException>(() => system.EditComponent(ordersId, ordersId, "BILLING", null));
    Assert.Equal("Orders", system.Components[0].Name);
  }

  [Fact]
  public void RemoveComponent_RemovesIt()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders");
    system.AddComponent(componentId, "Orders", null);

    // When
    system.RemoveComponent(componentId);

    // Then
    Assert.Empty(system.Components);
  }

  [Fact]
  public void EditDetails_ChangesIdNameAndDescription()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId newId = ItemId.Parse("web-shop");

    // When
    system.EditDetails(newId, "Web shop", "Sells online");

    // Then
    Assert.Equal(newId, system.Id);
    Assert.Equal("Web shop", system.Name);
    Assert.Equal("Sells online", system.Description);
  }

  [Fact]
  public void EditDetails_RejectsAnInvalidIdOrBlankName()
  {
    // Given
    ItemId id = ItemId.Parse("shop");
    SoftwareSystem system = new SoftwareSystem(id, "Shop", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.EditDetails(id, " ", null));
    Assert.Equal("Shop", system.Name);
  }

  [Fact]
  public void EditDetails_WhenTheIdChanges_UpdatesEveryComponentsSystemId()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(ItemId.Parse("orders"), "Orders", null);
    system.AddComponent(ItemId.Parse("billing"), "Billing", null);
    ItemId newId = ItemId.Parse("web-shop");

    // When
    system.EditDetails(newId, "Shop", null);

    // Then
    Assert.All(system.Components, component => Assert.Equal(newId, component.SystemId));
  }

  [Fact]
  public void SetSharedCodeLocation_StoresTheRelativePath()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    string relativePath = "../shop-code";

    // When
    system.SetSharedCodeLocation(relativePath);

    // Then
    Assert.Equal(relativePath, system.SharedCodeLocation);
  }

  [Fact]
  public void AddBuildUnit_AddsItToItsComponent()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders", "billing");
    ItemId componentId = ItemId.Parse("orders");
    ItemId buildUnitId = ItemId.Parse("api");
    CodePath codePath = CodePath.Parse("src/Orders.Api/Orders.Api.csproj");

    // When
    system.AddBuildUnit(componentId, buildUnitId, "Orders API", "Web API", codePath);

    // Then
    Component orders = system.Components.Single(component => component.Id == componentId);
    BuildUnit buildUnit = Assert.Single(orders.BuildUnits);
    Assert.Equal(buildUnitId, buildUnit.Id);
    Assert.Equal("Orders API", buildUnit.Name);
    Assert.Equal("Web API", buildUnit.Description);
    Assert.Equal(codePath, buildUnit.CodePath);
    Assert.Equal(componentId, buildUnit.ComponentId);
    Assert.Empty(system.Components.Single(component => component.Id.Value == "billing").BuildUnits);
  }

  [Fact]
  public void AddBuildUnit_RefusesAnIdTakenInTheSameComponent()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    ItemId componentId = ItemId.Parse("orders");
    ItemId buildUnitId = ItemId.Parse("api");
    system.AddBuildUnit(componentId, buildUnitId, "Orders API", null, null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddBuildUnit(componentId, buildUnitId, "Other", null, null));
    Assert.Single(system.Components[0].BuildUnits);
  }

  [Fact]
  public void AddBuildUnit_RefusesANameTakenInTheSameComponentIgnoringCase()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    ItemId componentId = ItemId.Parse("orders");
    system.AddBuildUnit(componentId, ItemId.Parse("api"), "Orders API", null, null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddBuildUnit(componentId, ItemId.Parse("api-2"), "orders api", null, null));
    Assert.Single(system.Components[0].BuildUnits);
  }

  [Fact]
  public void AddBuildUnit_AllowsTheSameIdAndNameInAnotherComponent()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders", "billing");
    ItemId buildUnitId = ItemId.Parse("api");
    system.AddBuildUnit(ItemId.Parse("orders"), buildUnitId, "API", null, null);

    // When
    system.AddBuildUnit(ItemId.Parse("billing"), buildUnitId, "API", null, null);

    // Then
    Assert.All(system.Components, component => Assert.Single(component.BuildUnits));
  }

  [Fact]
  public void AddBuildUnit_RefusesABlankName()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"), " ", null, null));
  }

  [Fact]
  public void AddBuildUnit_RefusesAnUnknownComponent()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddBuildUnit(ItemId.Parse("billing"), ItemId.Parse("api"), "API", null, null));
  }

  [Fact]
  public void EditComponent_KeepsItsBuildUnitsAndTheyFollowANewId()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-service");
    system.AddBuildUnit(oldId, ItemId.Parse("api"), "API", null, null);

    // When
    system.EditComponent(oldId, newId, "Orders service", null);

    // Then
    BuildUnit buildUnit = Assert.Single(system.Components[0].BuildUnits);
    Assert.Equal("api", buildUnit.Id.Value);
    Assert.Equal(newId, buildUnit.ComponentId);
  }

  [Fact]
  public void EditDetails_KeepsEveryComponentsBuildUnits()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    system.AddBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"), "API", null, null);

    // When
    system.EditDetails(ItemId.Parse("store"), "Store", null);

    // Then
    Assert.Single(system.Components[0].BuildUnits);
  }

  [Fact]
  public void Restore_PutsBuildUnitsInTheirComponents()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    ItemId ordersId = ItemId.Parse("orders");
    CodePath codePath = CodePath.Parse("src/Orders.Api");
    BuildUnit api = new BuildUnit(ItemId.Parse("api"), "Orders API", "Web API", codePath, ordersId);
    Component orders = new Component(ordersId, "Orders", null, systemId, new[] { api });

    // When
    SoftwareSystem system = SoftwareSystem.Restore(systemId, "Shop", null, null, null, new[] { orders });

    // Then
    BuildUnit restored = Assert.Single(system.Components[0].BuildUnits);
    Assert.Equal("api", restored.Id.Value);
    Assert.Equal("Orders API", restored.Name);
    Assert.Equal("Web API", restored.Description);
    Assert.Equal(codePath, restored.CodePath);
    Assert.Equal(ordersId, restored.ComponentId);
  }

  [Fact]
  public void Restore_RefusesBuildUnitsThatBreakARule()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    BuildUnit first = new BuildUnit(apiId, "Orders API", null, null, ordersId);
    BuildUnit second = new BuildUnit(apiId, "Another API", null, null, ordersId);
    Component orders = new Component(ordersId, "Orders", null, systemId, new[] { first, second });

    // When / Then
    Assert.Throws<DomainRuleException>(() => SoftwareSystem.Restore(systemId, "Shop", null, null, null, new[] { orders }));
  }

  [Fact]
  public void Restore_WithRegions_GoesThroughTheSameRules()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    ItemId domainId = ItemId.Parse("domain");
    Region inner = RegionInside("orders", "Orders", domainId);
    Region outer = RegionInside("domain", "Domain", null);
    Region sameName = RegionInside("other", "DOMAIN", null);
    Region lost = RegionInside("lost", "Lost", ItemId.Parse("missing"));

    // When
    SoftwareSystem system = Restored(systemId, inner, outer);

    // Then
    Assert.Equal(new[] { inner, outer }, system.Regions);
    Assert.ThrowsAny<DomainRuleException>(() => Restored(systemId, outer, sameName));
    Assert.ThrowsAny<DomainRuleException>(() => Restored(systemId, outer, lost));
  }

  [Fact]
  public void EditBuildUnit_ChangesItsDetails()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId oldId = ItemId.Parse("api");
    ItemId newId = ItemId.Parse("web-api");
    system.AddBuildUnit(ordersId, oldId, "API", null, null);
    CodePath codePath = CodePath.Parse("src/Web");

    // When
    system.EditBuildUnit(ordersId, oldId, newId, "Web API", "Public API", codePath);

    // Then
    BuildUnit buildUnit = Assert.Single(system.Components[0].BuildUnits);
    Assert.Equal(newId, buildUnit.Id);
    Assert.Equal("Web API", buildUnit.Name);
    Assert.Equal("Public API", buildUnit.Description);
    Assert.Equal(codePath, buildUnit.CodePath);
  }

  [Fact]
  public void EditBuildUnit_RefusesAnIdOrNameTakenInTheSameComponent()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    system.AddBuildUnit(ordersId, apiId, "API", null, null);
    system.AddBuildUnit(ordersId, ItemId.Parse("worker"), "Worker", null, null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.EditBuildUnit(ordersId, apiId, ItemId.Parse("worker"), "API", null, null));
    Assert.Throws<DomainRuleException>(() => system.EditBuildUnit(ordersId, apiId, apiId, "worker", null, null));
  }

  [Fact]
  public void RemoveBuildUnit_RemovesIt()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    system.AddBuildUnit(ordersId, apiId, "API", null, null);
    system.AddBuildUnit(ordersId, ItemId.Parse("worker"), "Worker", null, null);

    // When
    system.RemoveBuildUnit(ordersId, apiId);

    // Then
    Assert.Equal("worker", Assert.Single(system.Components[0].BuildUnits).Id.Value);
  }

  [Fact]
  public void RemoveBuildUnit_RefusesAnUnknownBuildUnit()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.RemoveBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api")));
  }

  [Fact]
  public void RemoveComponent_RemovesItsBuildUnits()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    ItemId ordersId = ItemId.Parse("orders");
    system.AddBuildUnit(ordersId, ItemId.Parse("api"), "API", null, null);

    // When
    system.RemoveComponent(ordersId);
    system.AddComponent(ordersId, "Orders", null);

    // Then
    Assert.Empty(system.Components[0].BuildUnits);
  }

  private static SoftwareSystem SystemWithComponents(params string[] componentIds)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    foreach (string componentId in componentIds)
    {
      system.AddComponent(ItemId.Parse(componentId), componentId, null);
    }

    return system;
  }

  [Fact]
  public void EditDetails_WithAnExternalSystemsId_Throws()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddExternalSystem(ItemId.Parse("payments"), "Payments", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.EditDetails(ItemId.Parse("payments"), "Shop", null));
  }

  [Fact]
  public void EditDetails_WithAnExternalSystemsName_Throws()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddExternalSystem(ItemId.Parse("payments"), "Payments", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.EditDetails(ItemId.Parse("shop"), "Payments", null));
  }

  [Fact]
  public void EditDetails_WithANewId_RePointsLinksToAndFromTheOpenSystem()
  {
    // Given
    ItemId shopId = ItemId.Parse("shop");
    ItemId webShopId = ItemId.Parse("web-shop");
    ItemId paymentsId = ItemId.Parse("payments");
    SoftwareSystem system = new SoftwareSystem(shopId, "Shop", null);
    system.AddExternalSystem(paymentsId, "Payments", null);
    system.AddIntegration(CallsOutTo(LinkEnd.ForSystem(shopId), LinkEnd.ForExternalSystem(paymentsId)));
    system.AddIntegration(CallsOutTo(LinkEnd.ForExternalSystem(paymentsId), LinkEnd.ForSystem(shopId)));

    // When
    system.EditDetails(webShopId, "Shop", null);

    // Then
    Assert.Equal(LinkEnd.ForSystem(webShopId), system.Integrations[0].Source);
    Assert.Equal(LinkEnd.ForSystem(webShopId), system.Integrations[1].Target);
    Assert.Equal(webShopId, Assert.Single(system.ExternalSystems).SystemId);
  }

  private static Integration CallsOutTo(LinkEnd source, LinkEnd target)
  {
    return new Integration(
      source,
      IntegrationCatalog.SystemDependencyId,
      target,
      IntegrationCatalog.SystemDependencyTargetId,
      IntegrationCatalog.CallsOutToId);
  }

  [Fact]
  public void AddBuildUnit_KeepsLanguageAdapter()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    ItemId componentId = ItemId.Parse("orders");
    ItemId csharp = ItemId.Parse("csharp");

    // When
    system.AddBuildUnit(componentId, ItemId.Parse("api"), "Orders API", null, null, csharp);

    // Then
    BuildUnit buildUnit = Assert.Single(system.Components[0].BuildUnits);
    Assert.Equal(csharp, buildUnit.LanguageAdapterId);
  }

  [Fact]
  public void EditBuildUnit_ChangesLanguageAdapter()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    ItemId componentId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    system.AddBuildUnit(componentId, apiId, "Orders API", null, null, ItemId.Parse("csharp"));

    // When
    system.EditBuildUnit(componentId, apiId, apiId, "Orders API", null, null, null);

    // Then
    BuildUnit buildUnit = Assert.Single(system.Components[0].BuildUnits);
    Assert.Null(buildUnit.LanguageAdapterId);
  }

  [Fact]
  public void Restore_KeepsLanguageAdapter()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId csharp = ItemId.Parse("csharp");
    BuildUnit api = new BuildUnit(ItemId.Parse("api"), "Orders API", null, null, ordersId, csharp);
    Component orders = new Component(ordersId, "Orders", null, systemId, new[] { api });

    // When
    SoftwareSystem system = SoftwareSystem.Restore(systemId, "Shop", null, null, null, new[] { orders });

    // Then
    BuildUnit restored = Assert.Single(system.Components[0].BuildUnits);
    Assert.Equal(csharp, restored.LanguageAdapterId);
  }

  [Fact]
  public void Restore_MemberWithFlow_KeepsIt()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    CodeOwner api = CodeOwner.ForBuildUnit(ordersId, apiId);
    CodeNode service = new CodeNode(CodeKey.Parse("T:Orders.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    MethodFlow flow = new MethodFlow(new[] { FlowStep.ForExit("0", "return", 4) });
    CodeNode place = new CodeNode(CodeKey.Parse("M:Orders.Service.Place"), CodeNodeKind.Member, "«method»", "Place", service.Key, service.Key, flow: flow);
    BuildUnitCode code = new BuildUnitCode(DateTimeOffset.UnixEpoch, null, new[] { service, place }, Array.Empty<Integration>(), true);
    BuildUnit apiUnit = new BuildUnit(apiId, "Orders API", null, null, ordersId).WithCode(code);
    Component orders = new Component(ordersId, "Orders", null, systemId, new[] { apiUnit });

    // When
    SoftwareSystem system = SoftwareSystem.Restore(systemId, "Shop", null, null, null, new[] { orders });

    // Then
    Assert.Same(flow, system.FlowOf(api, place.Key));
    Assert.True(Assert.Single(system.Components[0].BuildUnits).Code!.HasFlows);
  }

  [Fact]
  public void Restore_WithPackageGroups_GoesThroughTheSameRules()
  {
    // Given
    PackageGroup logging = new PackageGroup(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }, null);
    PackageGroup sameId = new PackageGroup(ItemId.Parse("logging"), "Other", null, new[] { "NLog" }, null);
    PackageGroup[] groups = new[] { logging, sameId };

    // When / Then
    Assert.Throws<DomainRuleException>(() => SoftwareSystem.Restore(
      ItemId.Parse("shop"),
      "Shop",
      null,
      null,
      null,
      Array.Empty<Component>(),
      packageGroups: groups));
  }

  [Fact]
  public void MovesNeeded_LeavesOutBuildUnitsAlreadyInTheTarget()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders", "billing");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    system.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null);
    system.AddBuildUnit(billingId, ItemId.Parse("worker"), "Worker", null, null);
    BuildUnitKey api = new BuildUnitKey(ordersId, ItemId.Parse("api"));
    BuildUnitKey worker = new BuildUnitKey(billingId, ItemId.Parse("worker"));

    // When
    IReadOnlyList<BuildUnitKey> needed = system.MovesNeeded(new[] { api, worker }, billingId);

    // Then
    Assert.Equal(new[] { api }, needed);
  }

  [Fact]
  public void MoveRefusalFor_NameTakenInTarget_GivesTheReason()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders", "billing");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    system.AddBuildUnit(ordersId, ItemId.Parse("api"), "Shared", null, null);
    system.AddBuildUnit(billingId, ItemId.Parse("worker"), "shared", null, null);
    BuildUnitKey api = new BuildUnitKey(ordersId, ItemId.Parse("api"));

    // When
    string? reason = system.MoveRefusalFor(new[] { api }, billingId);

    // Then
    Assert.Equal("Another build unit in \"billing\" is already named \"shared\".", reason);
  }

  [Fact]
  public void MoveRefusalFor_TwoMovedShareAName_GivesTheReason()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders", "sales", "billing");
    ItemId billingId = ItemId.Parse("billing");
    system.AddBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"), "API", null, null);
    system.AddBuildUnit(ItemId.Parse("sales"), ItemId.Parse("web"), "api", null, null);
    BuildUnitKey api = new BuildUnitKey(ItemId.Parse("orders"), ItemId.Parse("api"));
    BuildUnitKey web = new BuildUnitKey(ItemId.Parse("sales"), ItemId.Parse("web"));

    // When
    string? reason = system.MoveRefusalFor(new[] { api, web }, billingId);

    // Then
    Assert.Equal("Another build unit in \"billing\" is already named \"API\".", reason);
  }

  [Fact]
  public void MoveRefusalFor_NoSuchComponent_GivesTheReason()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders");
    ItemId ordersId = ItemId.Parse("orders");
    system.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null);
    BuildUnitKey api = new BuildUnitKey(ordersId, ItemId.Parse("api"));

    // When
    string? reason = system.MoveRefusalFor(new[] { api }, ItemId.Parse("missing"));

    // Then
    Assert.Equal("There's no component with the ID \"missing\".", reason);
  }

  [Fact]
  public void MoveRefusalFor_AllowedMove_IsNull()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders", "billing");
    ItemId ordersId = ItemId.Parse("orders");
    system.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null);
    BuildUnitKey api = new BuildUnitKey(ordersId, ItemId.Parse("api"));

    // When
    string? reason = system.MoveRefusalFor(new[] { api }, ItemId.Parse("billing"));

    // Then
    Assert.Null(reason);
  }

  [Fact]
  public void MoveBuildUnits_OneRefused_MovesNone()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders", "billing");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    system.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null);
    system.AddBuildUnit(ordersId, ItemId.Parse("worker"), "Worker", null, null);
    system.AddBuildUnit(billingId, ItemId.Parse("worker"), "Billing worker", null, null);
    BuildUnitKey api = new BuildUnitKey(ordersId, ItemId.Parse("api"));
    BuildUnitKey worker = new BuildUnitKey(ordersId, ItemId.Parse("worker"));

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.MoveBuildUnits(new[] { api, worker }, billingId));
    Assert.Equal(2, system.ComponentWithId(ordersId).BuildUnits.Count);
    Assert.Single(system.ComponentWithId(billingId).BuildUnits);
  }

  [Fact]
  public void MoveBuildUnits_MovesEachWithItsLinks()
  {
    // Given
    SoftwareSystem system = SystemWithComponents("orders", "billing");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    ItemId apiId = ItemId.Parse("api");
    ItemId domainId = ItemId.Parse("domain");
    system.AddBuildUnit(ordersId, apiId, "Orders API", null, null);
    system.AddBuildUnit(ordersId, domainId, "Domain", null, null);
    LinkEnd apiBefore = LinkEnd.ForBuildUnit(ordersId, apiId);
    LinkEnd domainBefore = LinkEnd.ForBuildUnit(ordersId, domainId);
    Integration reference = new Integration(
      apiBefore,
      IntegrationCatalog.PackageManagerId,
      domainBefore,
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);

    system.AddIntegration(reference);
    BuildUnitKey api = new BuildUnitKey(ordersId, apiId);
    BuildUnitKey domain = new BuildUnitKey(ordersId, domainId);

    // When
    system.MoveBuildUnits(new[] { api, domain }, billingId);

    // Then
    Assert.Empty(system.ComponentWithId(ordersId).BuildUnits);
    Assert.Equal(2, system.ComponentWithId(billingId).BuildUnits.Count);
    Integration link = Assert.Single(system.Integrations);
    Assert.Equal(LinkEnd.ForBuildUnit(billingId, apiId), link.Source);
    Assert.Equal(LinkEnd.ForBuildUnit(billingId, domainId), link.Target);
  }

  private static Region RegionInside(string id, string name, ItemId? parentId)
  {
    RegionColor pink = RegionColor.Parse("#F8BBD0");

    return new Region(ItemId.Parse(id), name, pink, MapLevelKey.ForSystem()) { Shape = RegionShape.Rectangle, ParentId = parentId };
  }

  private static SoftwareSystem Restored(ItemId systemId, params Region[] regions)
  {
    return SoftwareSystem.Restore(systemId, "Shop", null, null, null, Array.Empty<Component>(), regions: regions);
  }
}
