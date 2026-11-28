using VizArchitect.Core.Storage;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class EditSystemDetailsChangeTests
{
  [Fact]
  public void WhenOnlyNameOrDescriptionChange_WritesOnlyTheSystemFile()
  {
    // Given
    ItemId id = ItemId.Parse("shop");
    SoftwareSystem system = new SoftwareSystem(id, "Shop", null);
    system.AddComponent(ItemId.Parse("orders"), "Orders", null);
    EditSystemDetailsChange change = new EditSystemDetailsChange(id, "Web shop", "Sells online");

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal("Web shop", system.Name);
    Assert.Equal(new[] { ItemRef.TheSystem }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }

  [Fact]
  public void WhenTheIdChanges_WritesTheSystemFileAndEveryComponentFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    system.AddComponent(ordersId, "Orders", null);
    system.AddComponent(billingId, "Billing", null);
    EditSystemDetailsChange change = new EditSystemDetailsChange(ItemId.Parse("web-shop"), "Shop", null);

    // When
    change.ApplyTo(system);

    // Then
    ItemRef[] expectedFiles = new[] { ItemRef.TheSystem, ItemRef.ForComponent(ordersId), ItemRef.ForComponent(billingId) };
    Assert.Equal(expectedFiles, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }

  [Fact]
  public void ApplyTo_WithANewId_AlsoWritesEveryExternalSystemFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId paymentsId = ItemId.Parse("payments");
    ItemId emailId = ItemId.Parse("email");
    system.AddExternalSystem(paymentsId, "Payments", null);
    system.AddExternalSystem(emailId, "Email", null);
    EditSystemDetailsChange change = new EditSystemDetailsChange(ItemId.Parse("web-shop"), "Shop", null);

    // When
    change.ApplyTo(system);

    // Then
    ItemRef[] expectedFiles = { ItemRef.TheSystem, ItemRef.ForExternalSystem(paymentsId), ItemRef.ForExternalSystem(emailId) };
    Assert.Equal(expectedFiles, change.FilesToWrite);
  }
}
