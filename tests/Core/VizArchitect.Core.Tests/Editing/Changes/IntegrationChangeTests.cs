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
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");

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

  [Fact]
  public void AddIntegrationChange_FromTheOpenSystem_WritesTheSystemFile()
  {
    // Given
    SoftwareSystem system = NewSystemWithPayments();
    Integration link = CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(PaymentsId));
    AddIntegrationChange change = new AddIntegrationChange(link);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { ItemRef.TheSystem }, change.FilesToWrite);
  }

  [Fact]
  public void AddIntegrationChange_FromAnExternalSystem_WritesItsFile()
  {
    // Given
    SoftwareSystem system = NewSystemWithPayments();
    Integration link = CallsOutTo(LinkEnd.ForExternalSystem(PaymentsId), LinkEnd.ForSystem(ShopId));
    AddIntegrationChange change = new AddIntegrationChange(link);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { ItemRef.ForExternalSystem(PaymentsId) }, change.FilesToWrite);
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

  private static SoftwareSystem NewSystemWithPayments()
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddExternalSystem(PaymentsId, "Payments", null);
    return system;
  }

  private static Integration WebToDomain()
  {
    return new Integration(
      LinkEnd.ForBuildUnit(OrdersId, WebId),
      IntegrationCatalog.PackageManagerId,
      LinkEnd.ForBuildUnit(OrdersId, DomainId),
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

  [Fact]
  public void AddIntegration_BetweenRegions_WritesTheSourceRegionsFile()
  {
    // Given
    ItemId uiId = ItemId.Parse("ui");
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddRegion(new Region(uiId, "UI", RegionColor.Parse("#F8BBD0"), MapLevelKey.ForSystem()) { Shape = RegionShape.Circle });
    system.AddRegion(new Region(DomainId, "Domain", RegionColor.Parse("#F8BBD0"), MapLevelKey.ForSystem()) { Shape = RegionShape.Circle });
    Integration link = new Integration(
      LinkEnd.ForRegion(uiId),
      IntegrationCatalog.DependentRegionId,
      LinkEnd.ForRegion(DomainId),
      IntegrationCatalog.NeededRegionId,
      IntegrationCatalog.DependsOnId);
    AddIntegrationChange change = new AddIntegrationChange(link);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(link, Assert.Single(system.Integrations));
    Assert.Equal(new[] { ItemRef.ForRegion(uiId) }, change.FilesToWrite);
  }
}
