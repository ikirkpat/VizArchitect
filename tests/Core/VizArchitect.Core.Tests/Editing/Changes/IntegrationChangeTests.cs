using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class IntegrationChangeTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId WebId = ItemId.Parse("web");
  private static readonly ItemId DomainId = ItemId.Parse("domain");

  [Fact]
  public void AddIntegrationChange_AddsTheLinkAndWritesTheSourceBuildUnitFile()
  {
    // Given
    SoftwareSystem system = NewSystemWithWebAndDomain();
    Integration link = WebToDomain();
    AddIntegrationChange change = new AddIntegrationChange(link);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(link, Assert.Single(system.Integrations));
    Assert.Equal(new[] { ItemRef.ForBuildUnit(OrdersId, WebId) }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }

  [Fact]
  public void RemoveIntegrationChange_RemovesTheLinkAndWritesTheSourceBuildUnitFile()
  {
    // Given
    SoftwareSystem system = NewSystemWithWebAndDomain();
    system.AddIntegration(WebToDomain());
    RemoveIntegrationChange change = new RemoveIntegrationChange(WebToDomain());

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(system.Integrations);
    Assert.Equal(new[] { ItemRef.ForBuildUnit(OrdersId, WebId) }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }

  private static Integration WebToDomain()
  {
    return new Integration(
      new BuildUnitRef(OrdersId, WebId),
      IntegrationCatalog.PackageManagerId,
      new BuildUnitRef(OrdersId, DomainId),
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);
  }

  private static SoftwareSystem NewSystemWithWebAndDomain()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, WebId, "Web", null, null);
    system.AddBuildUnit(OrdersId, DomainId, "Domain", null, null);
    return system;
  }
}
