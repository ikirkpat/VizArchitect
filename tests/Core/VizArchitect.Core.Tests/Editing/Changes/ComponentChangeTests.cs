using VizArchitect.Core.Storage;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class ComponentChangeTests
{
  [Fact]
  public void AddComponentChange_WritesTheNewComponentsFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders");
    AddComponentChange change = new AddComponentChange(componentId, "Orders", null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Single(system.Components);
    Assert.Equal(new[] { ItemRef.ForComponent(componentId) }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }

  [Fact]
  public void AddComponentChange_SetsAnAddedSummaryWithTheName()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    AddComponentChange change = new AddComponentChange(ItemId.Parse("orders"), "Orders", null);

    // When
    change.ApplyTo(system);

    // Then
    ChangeSummary summary = change.Summary!;
    Assert.Equal(ChangeAction.Added, summary.Action);
    Assert.Equal(ItemKind.Component, summary.ItemKind);
    Assert.Equal(new[] { "Orders" }, summary.ItemNames);
    Assert.Equal(1, summary.Count);
  }

  [Fact]
  public void EditComponentChange_WhenTheIdChanges_DeletesTheOldFileAndWritesTheNewOne()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-api");
    system.AddComponent(oldId, "Orders", null);
    EditComponentChange change = new EditComponentChange(oldId, newId, "Orders API", null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(newId, system.Components[0].Id);
    Assert.Equal(new[] { ItemRef.ForComponent(newId) }, change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForComponent(oldId) }, change.FilesToDelete);
  }

  [Fact]
  public void EditComponentChange_WithANewId_WritesTheFilesOfGroupsHomedOnIt()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("sales");
    ItemId loggingId = ItemId.Parse("logging");
    system.AddComponent(oldId, "Orders", null);
    system.SetExternalPackages(new[] { new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()) });
    system.AddPackageGroup(loggingId, "Logging", null, new[] { "Serilog" }, MapLevelKey.ForComponent(oldId));
    EditComponentChange change = new EditComponentChange(oldId, newId, "Sales", null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForPackageGroup(loggingId), change.FilesToWrite);
  }

  [Fact]
  public void EditComponentChange_WithANewId_WritesTheFilesOfRegionsHoldingIt()
  {
    // Given
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("sales");
    SoftwareSystem system = SystemWithTwoRegions(oldId);
    EditComponentChange edit = new EditComponentChange(oldId, newId, "Sales", null);
    RemoveComponentChange removal = new RemoveComponentChange(newId);

    // When
    edit.ApplyTo(system);
    removal.ApplyTo(system);

    // Then
    ItemRef holding = ItemRef.ForRegion(ItemId.Parse("domain"));
    ItemRef other = ItemRef.ForRegion(ItemId.Parse("ui"));
    Assert.Contains(holding, edit.FilesToWrite);
    Assert.DoesNotContain(other, edit.FilesToWrite);
    Assert.Contains(holding, removal.FilesToWrite);
    Assert.DoesNotContain(other, removal.FilesToWrite);
  }

  // A component, a "domain" region holding it, and an empty "ui" region.
  private static SoftwareSystem SystemWithTwoRegions(ItemId componentId)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(componentId, "Orders", null);
    Region ui = new Region(ItemId.Parse("ui"), "UI", RegionColor.Parse("#F8BBD0"), MapLevelKey.ForSystem()) { Shape = RegionShape.Circle };
    system.AddRegion(ui);
    system.AddRegion(ui with { Id = ItemId.Parse("domain"), Name = "Domain", Nodes = new[] { PlacedNode.ForComponent(componentId) } });
    return system;
  }

  [Fact]
  public void RemoveComponentChange_DeletesTheComponentsFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders");
    system.AddComponent(componentId, "Orders", null);
    RemoveComponentChange change = new RemoveComponentChange(componentId);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(system.Components);
    Assert.Empty(change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForComponent(componentId) }, change.FilesToDelete);
  }

  [Fact]
  public void EditComponentChange_ExposesItsCurrentAndNewId()
  {
    // Given
    ItemId currentId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-api");

    // When
    EditComponentChange change = new EditComponentChange(currentId, newId, "Orders API", null);

    // Then
    Assert.Equal(currentId, change.CurrentId);
    Assert.Equal(newId, change.Id);
  }

  [Fact]
  public void RemoveComponentChange_DeletesItsBuildUnitsFiles()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId componentId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    ItemId workerId = ItemId.Parse("worker");
    system.AddComponent(componentId, "Orders", null);
    system.AddBuildUnit(componentId, apiId, "API", null, null);
    system.AddBuildUnit(componentId, workerId, "Worker", null, null);
    RemoveComponentChange change = new RemoveComponentChange(componentId);

    // When
    change.ApplyTo(system);

    // Then
    ItemRef[] expected =
    {
      ItemRef.ForComponent(componentId),
      ItemRef.ForBuildUnit(componentId, apiId),
      ItemRef.ForBuildUnit(componentId, workerId),
    };

    Assert.Equal(expected, change.FilesToDelete);
  }

  [Fact]
  public void EditComponentChange_WithANewId_WritesItsBuildUnitsUnderTheNewIdAndDeletesTheOld()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-service");
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(oldId, "Orders", null);
    system.AddBuildUnit(oldId, apiId, "API", null, null);
    EditComponentChange change = new EditComponentChange(oldId, newId, "Orders service", null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { ItemRef.ForComponent(newId), ItemRef.ForBuildUnit(newId, apiId) }, change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForComponent(oldId), ItemRef.ForBuildUnit(oldId, apiId) }, change.FilesToDelete);
  }

  [Fact]
  public void RemoveComponentChange_WritesOutsideSourcesThatLinkedIn()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    system.AddComponent(ordersId, "Orders", null);
    system.AddBuildUnit(ordersId, ItemId.Parse("web"), "Web", null, null);
    RemoveComponentChange change = new RemoveComponentChange(ordersId);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(change.FilesToWrite);
  }

  [Fact]
  public void RemoveComponentChange_DeletesCodeFiles()
  {
    // Given
    SoftwareSystem system = BuildUnitChangeTests.SystemWithGeneratedApiCallingCore();
    ItemId ordersId = ItemId.Parse("orders");
    RemoveComponentChange change = new RemoveComponentChange(ordersId);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForBuildUnitCode(ordersId, ItemId.Parse("api")), change.FilesToDelete);
    Assert.DoesNotContain(ItemRef.ForBuildUnitCode(ordersId, ItemId.Parse("core")), change.FilesToDelete);
  }

  [Fact]
  public void EditComponentChange_NewId_MovesCodeFiles()
  {
    // Given
    SoftwareSystem system = BuildUnitChangeTests.SystemWithGeneratedApiCallingCore();
    ItemId ordersId = ItemId.Parse("orders");
    ItemId salesId = ItemId.Parse("sales");
    EditComponentChange change = new EditComponentChange(ordersId, salesId, "Sales", null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForBuildUnitCode(salesId, ItemId.Parse("api")), change.FilesToWrite);
    Assert.Contains(ItemRef.ForBuildUnitCode(ordersId, ItemId.Parse("api")), change.FilesToDelete);
    Assert.DoesNotContain(ItemRef.ForBuildUnitCode(salesId, ItemId.Parse("core")), change.FilesToWrite);
  }
}
