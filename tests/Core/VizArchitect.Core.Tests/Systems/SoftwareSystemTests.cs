using VizArchitect.Core.Systems;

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
}

