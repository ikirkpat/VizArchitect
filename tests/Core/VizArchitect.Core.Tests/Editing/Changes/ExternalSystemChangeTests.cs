using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class ExternalSystemChangeTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");
  private static readonly ItemId EmailId = ItemId.Parse("email");

  [Fact]
  public void AddExternalSystemChange_AddsItAndWritesItsFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    AddExternalSystemChange change = new AddExternalSystemChange(PaymentsId, "Payments", null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(PaymentsId, Assert.Single(system.ExternalSystems).Id);
    Assert.Equal(new[] { ItemRef.ForExternalSystem(PaymentsId) }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }

  [Fact]
  public void EditExternalSystemChange_WithANewId_DeletesTheOldFileWritesTheNewOneAndTheFilesOfSourcesLinkingToIt()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddExternalSystem(PaymentsId, "Payments", null);
    system.AddExternalSystem(EmailId, "Email", null);
    system.AddIntegration(CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(PaymentsId)));
    system.AddIntegration(CallsOutTo(LinkEnd.ForExternalSystem(EmailId), LinkEnd.ForExternalSystem(PaymentsId)));
    ItemId cardsId = ItemId.Parse("cards");
    EditExternalSystemChange change = new EditExternalSystemChange(PaymentsId, cardsId, "Payments", null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(PaymentsId, change.CurrentId);
    Assert.Equal(cardsId, change.Id);
    ItemRef[] expectedWrites = { ItemRef.ForExternalSystem(cardsId), ItemRef.TheSystem, ItemRef.ForExternalSystem(EmailId) };
    Assert.Equal(expectedWrites, change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForExternalSystem(PaymentsId) }, change.FilesToDelete);
  }

  [Fact]
  public void RemoveExternalSystemChange_DeletesItsFileAndWritesTheFilesOfSourcesThatLinkedToIt()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddExternalSystem(PaymentsId, "Payments", null);
    system.AddExternalSystem(EmailId, "Email", null);
    system.AddIntegration(CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(PaymentsId)));
    system.AddIntegration(CallsOutTo(LinkEnd.ForExternalSystem(EmailId), LinkEnd.ForExternalSystem(PaymentsId)));
    system.AddIntegration(CallsOutTo(LinkEnd.ForExternalSystem(PaymentsId), LinkEnd.ForExternalSystem(EmailId)));
    RemoveExternalSystemChange change = new RemoveExternalSystemChange(PaymentsId);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(EmailId, Assert.Single(system.ExternalSystems).Id);
    Assert.Equal(new[] { ItemRef.TheSystem, ItemRef.ForExternalSystem(EmailId) }, change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForExternalSystem(PaymentsId) }, change.FilesToDelete);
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
}
