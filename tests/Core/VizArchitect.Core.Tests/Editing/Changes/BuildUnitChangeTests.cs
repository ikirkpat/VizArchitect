using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class BuildUnitChangeTests
{
  private static readonly ItemId Orders = ItemId.Parse("orders");
  private static readonly ItemId Api = ItemId.Parse("api");
  private static readonly ItemId Core = ItemId.Parse("core");

  [Fact]
  public void AddBuildUnitChange_WritesTheBuildUnitsFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders");
    ItemId buildUnitId = ItemId.Parse("api");
    system.AddComponent(componentId, "Orders", null);
    CodePath codePath = CodePath.Parse("src/Api");
    AddBuildUnitChange change = new AddBuildUnitChange(componentId, buildUnitId, "API", null, codePath);

    // When
    change.ApplyTo(system);

    // Then
    BuildUnit buildUnit = Assert.Single(system.Components[0].BuildUnits);
    Assert.Equal(codePath, buildUnit.CodePath);
    Assert.Equal(new[] { ItemRef.ForBuildUnit(componentId, buildUnitId) }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }

  [Fact]
  public void EditBuildUnitChange_WithANewId_WritesTheNewFileAndDeletesTheOld()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders");
    ItemId oldId = ItemId.Parse("api");
    ItemId newId = ItemId.Parse("web-api");
    system.AddComponent(componentId, "Orders", null);
    system.AddBuildUnit(componentId, oldId, "API", null, null);
    EditBuildUnitChange change = new EditBuildUnitChange(componentId, oldId, newId, "Web API", null, null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(newId, Assert.Single(system.Components[0].BuildUnits).Id);
    Assert.Equal(new[] { ItemRef.ForBuildUnit(componentId, newId) }, change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForBuildUnit(componentId, oldId) }, change.FilesToDelete);
  }

  [Fact]
  public void EditBuildUnitChange_WithANewId_WritesTheFilesOfGroupsHomedInsideIt()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId loggingId = ItemId.Parse("logging");
    system.AddComponent(Orders, "Orders", null);
    system.AddBuildUnit(Orders, Api, "API", null, null);
    system.SetExternalPackages(new[] { new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()) });
    MapLevelKey home = MapLevelKey.ForBox(CodeOwner.ForBuildUnit(Orders, Api), null);
    system.AddPackageGroup(loggingId, "Logging", null, new[] { "Serilog" }, home);
    EditBuildUnitChange change = new EditBuildUnitChange(Orders, Api, Core, "API", null, null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForPackageGroup(loggingId), change.FilesToWrite);
  }

  [Fact]
  public void EditBuildUnitChange_WithANewId_WritesTheFilesOfRegionsHoldingIt()
  {
    // Given
    ItemId domainId = ItemId.Parse("domain");
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(Orders, "Orders", null);
    system.AddBuildUnit(Orders, Api, "API", null, null);
    system.AddRegion(new Region(domainId, "Domain", RegionColor.Parse("#F8BBD0"), MapLevelKey.ForSystem())
    {
      Shape = RegionShape.Circle,
      Nodes = new[] { PlacedNode.ForBuildUnit(Orders, Api) },
    });
    EditBuildUnitChange edit = new EditBuildUnitChange(Orders, Api, Core, "API", null, null);
    RemoveBuildUnitChange removal = new RemoveBuildUnitChange(Orders, Core);

    // When
    edit.ApplyTo(system);
    removal.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForRegion(domainId), edit.FilesToWrite);
    Assert.Contains(ItemRef.ForRegion(domainId), removal.FilesToWrite);
  }

  [Fact]
  public void EditBuildUnitChange_ExposesComponentIdCurrentIdAndId()
  {
    // Given
    ItemId componentId = ItemId.Parse("orders");
    ItemId oldId = ItemId.Parse("api");
    ItemId newId = ItemId.Parse("web-api");

    // When
    EditBuildUnitChange change = new EditBuildUnitChange(componentId, oldId, newId, "Web API", null, null);

    // Then
    Assert.Equal(componentId, change.ComponentId);
    Assert.Equal(oldId, change.CurrentId);
    Assert.Equal(newId, change.Id);
  }

  [Fact]
  public void RemoveBuildUnitChange_DeletesItsFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(componentId, "Orders", null);
    system.AddBuildUnit(componentId, apiId, "API", null, null);
    RemoveBuildUnitChange change = new RemoveBuildUnitChange(componentId, apiId);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(system.Components[0].BuildUnits);
    Assert.Empty(change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForBuildUnit(componentId, apiId) }, change.FilesToDelete);
  }

  [Fact]
  public void RemoveBuildUnitChange_WritesTheFilesOfBuildUnitsThatLinkedToIt()
  {
    // Given
    SoftwareSystem system = SystemWithWebLinkingToDomain();
    ItemId ordersId = ItemId.Parse("orders");
    RemoveBuildUnitChange change = new RemoveBuildUnitChange(ordersId, ItemId.Parse("domain"));

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { ItemRef.ForBuildUnit(ordersId, ItemId.Parse("web")) }, change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForBuildUnit(ordersId, ItemId.Parse("domain")) }, change.FilesToDelete);
  }

  [Fact]
  public void EditBuildUnitChange_NewId_WritesTheFilesOfBuildUnitsThatLinkedToIt()
  {
    // Given
    SoftwareSystem system = SystemWithWebLinkingToDomain();
    ItemId ordersId = ItemId.Parse("orders");
    ItemId coreId = ItemId.Parse("core");
    EditBuildUnitChange change = new EditBuildUnitChange(ordersId, ItemId.Parse("domain"), coreId, "Core", null, null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(
      new[] { ItemRef.ForBuildUnit(ordersId, coreId), ItemRef.ForBuildUnit(ordersId, ItemId.Parse("web")) },
      change.FilesToWrite);
  }

  private static SoftwareSystem SystemWithWebLinkingToDomain()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    system.AddComponent(ordersId, "Orders", null);
    system.AddBuildUnit(ordersId, ItemId.Parse("web"), "Web", null, null);
    system.AddBuildUnit(ordersId, ItemId.Parse("domain"), "Domain", null, null);

    Integration link = new Integration(
      LinkEnd.ForBuildUnit(ordersId, ItemId.Parse("web")),
      IntegrationCatalog.PackageManagerId,
      LinkEnd.ForBuildUnit(ordersId, ItemId.Parse("domain")),
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);
    system.AddIntegration(link);
    return system;
  }

  [Fact]
  public void AddBuildUnitChange_KeepsLanguageAdapter()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders");
    ItemId csharp = ItemId.Parse("csharp");
    system.AddComponent(componentId, "Orders", null);
    AddBuildUnitChange change = new AddBuildUnitChange(componentId, ItemId.Parse("api"), "API", null, null, csharp);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(csharp, Assert.Single(system.Components[0].BuildUnits).LanguageAdapterId);
  }

  [Fact]
  public void EditBuildUnitChange_ChangesLanguageAdapter()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    ItemId csharp = ItemId.Parse("csharp");
    system.AddComponent(componentId, "Orders", null);
    system.AddBuildUnit(componentId, apiId, "API", null, null);
    EditBuildUnitChange change = new EditBuildUnitChange(componentId, apiId, apiId, "API", null, null, csharp);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(csharp, Assert.Single(system.Components[0].BuildUnits).LanguageAdapterId);
  }

  [Fact]
  public void RemoveBuildUnitChange_DeletesCodeFile()
  {
    // Given
    SoftwareSystem system = SystemWithGeneratedApiCallingCore();
    RemoveBuildUnitChange change = new RemoveBuildUnitChange(Orders, Api);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForBuildUnitCode(Orders, Api), change.FilesToDelete);
  }

  [Fact]
  public void RemoveBuildUnitChange_NoCode_DeletesNoCodeFile()
  {
    // Given
    SoftwareSystem system = SystemWithGeneratedApiCallingCore();
    RemoveBuildUnitChange change = new RemoveBuildUnitChange(Orders, Core);

    // When
    change.ApplyTo(system);

    // Then
    Assert.DoesNotContain(ItemRef.ForBuildUnitCode(Orders, Core), change.FilesToDelete);
  }

  [Fact]
  public void EditBuildUnitChange_NewId_MovesCodeFile()
  {
    // Given
    SoftwareSystem system = SystemWithGeneratedApiCallingCore();
    ItemId newId = ItemId.Parse("web");
    EditBuildUnitChange change = new EditBuildUnitChange(Orders, Api, newId, "Web", null, null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForBuildUnitCode(Orders, newId), change.FilesToWrite);
    Assert.Contains(ItemRef.ForBuildUnitCode(Orders, Api), change.FilesToDelete);
  }

  [Fact]
  public void EditBuildUnitChange_NewId_RewritesCodeFilesLinkingIntoIt()
  {
    // Given
    SoftwareSystem system = SystemWithGeneratedApiCallingCore();
    EditBuildUnitChange change = new EditBuildUnitChange(Orders, Core, ItemId.Parse("domain"), "Domain", null, null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForBuildUnitCode(Orders, Api), change.FilesToWrite);
  }

  [Fact]
  public void MoveBuildUnitsChange_WritesTheNewFilesAndDeletesTheOldOnes()
  {
    // Given
    SoftwareSystem system = SystemWithWebLinkingToDomain();
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    ItemId domainId = ItemId.Parse("domain");
    system.AddComponent(billingId, "Billing", null);
    BuildUnitKey domain = new BuildUnitKey(ordersId, domainId);
    MoveBuildUnitsChange change = new MoveBuildUnitsChange(new[] { domain }, billingId);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForBuildUnit(billingId, domainId), change.FilesToWrite);
    Assert.Contains(ItemRef.ForBuildUnit(ordersId, ItemId.Parse("web")), change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForBuildUnit(ordersId, domainId) }, change.FilesToDelete);
  }

  [Fact]
  public void MoveBuildUnitsChange_MovesTheCodeFileAndRewritesCodeFilesLinkingIn()
  {
    // Given
    SoftwareSystem system = SystemWithGeneratedApiCallingCore();
    ItemId billingId = ItemId.Parse("billing");
    system.AddComponent(billingId, "Billing", null);
    BuildUnitKey api = new BuildUnitKey(Orders, Api);
    BuildUnitKey core = new BuildUnitKey(Orders, Core);
    MoveBuildUnitsChange change = new MoveBuildUnitsChange(new[] { core, api }, billingId);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForBuildUnitCode(billingId, Api), change.FilesToWrite);
    Assert.Contains(ItemRef.ForBuildUnitCode(Orders, Api), change.FilesToDelete);
  }

  [Fact]
  public void MoveBuildUnitsChange_RewritesCodeFilesOfBuildUnitsLeftBehindThatLinkIn()
  {
    // Given
    SoftwareSystem system = SystemWithGeneratedApiCallingCore();
    ItemId billingId = ItemId.Parse("billing");
    system.AddComponent(billingId, "Billing", null);
    BuildUnitKey core = new BuildUnitKey(Orders, Core);
    MoveBuildUnitsChange change = new MoveBuildUnitsChange(new[] { core }, billingId);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForBuildUnitCode(Orders, Api), change.FilesToWrite);
  }

  [Fact]
  public void MoveBuildUnitsChange_WritesTheFilesOfGroupsHomedInsideIt()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId loggingId = ItemId.Parse("logging");
    ItemId billingId = ItemId.Parse("billing");
    system.AddComponent(Orders, "Orders", null);
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(Orders, Api, "API", null, null);
    system.SetExternalPackages(new[] { new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()) });
    MapLevelKey home = MapLevelKey.ForBox(CodeOwner.ForBuildUnit(Orders, Api), null);
    system.AddPackageGroup(loggingId, "Logging", null, new[] { "Serilog" }, home);
    BuildUnitKey api = new BuildUnitKey(Orders, Api);
    MoveBuildUnitsChange change = new MoveBuildUnitsChange(new[] { api }, billingId);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForPackageGroup(loggingId), change.FilesToWrite);
  }

  [Fact]
  public void MoveBuildUnitsChange_SummaryIsMovedWithNamesAndTarget()
  {
    // Given
    SoftwareSystem system = SystemWithGeneratedApiCallingCore();
    ItemId billingId = ItemId.Parse("billing");
    system.AddComponent(billingId, "Billing", null);
    BuildUnitKey api = new BuildUnitKey(Orders, Api);
    BuildUnitKey core = new BuildUnitKey(Orders, Core);
    MoveBuildUnitsChange change = new MoveBuildUnitsChange(new[] { api, core }, billingId);

    // When
    change.ApplyTo(system);

    // Then
    ChangeSummary expected = ChangeSummary.ForMany(ChangeAction.Moved, ItemKind.BuildUnit, new[] { "API", "Core" }, "Billing");
    Assert.Equal(expected.Action, change.Summary!.Action);
    Assert.Equal(expected.ItemKind, change.Summary.ItemKind);
    Assert.Equal(expected.ItemNames, change.Summary.ItemNames);
    Assert.Equal(expected.TargetName, change.Summary.TargetName);
  }

  internal static SoftwareSystem SystemWithGeneratedApiCallingCore()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(Orders, "Orders", null);
    system.AddBuildUnit(Orders, Api, "API", null, null);
    system.AddBuildUnit(Orders, Core, "Core", null, null);
    CodeNode service = new CodeNode(CodeKey.Parse("T:Api.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    LinkEnd source = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(Orders, Api), service.Key);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Member, CodeOwner.ForBuildUnit(Orders, Core), CodeKey.Parse("M:Core.Store.Write"));
    Integration call = new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    system.SetBuildUnitCode(Orders, Api, new BuildUnitCode(DateTimeOffset.Now, null, new[] { service }, new[] { call }));
    return system;
  }
}
