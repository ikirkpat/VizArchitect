using VizArchitect.Core.Storage;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;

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
}
