using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemRegionTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId DomainId = ItemId.Parse("domain");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly RegionColor Pink = RegionColor.Parse("#F8BBD0");

  [Fact]
  public void AddRegion_WithIdNameShapeAndColor_HoldsTheRegionAndItsHomeLevel()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    MapLevelKey home = MapLevelKey.ForSystem();

    // When
    system.AddRegion(new Region(DomainId, "Domain", Pink, home) { Description = "The rules", Shape = RegionShape.Circle, IsHollow = true });

    // Then
    Region region = Assert.Single(system.Regions);
    Assert.Equal(DomainId, region.Id);
    Assert.Equal("Domain", region.Name);
    Assert.Equal("The rules", region.Description);
    Assert.Equal(RegionShape.Circle, region.Shape);
    Assert.True(region.IsHollow);
    Assert.Equal(Pink, region.Color);
    Assert.Null(region.ParentId);
    Assert.Equal(home, region.Home);
    Assert.Empty(region.Nodes);
    Assert.Empty(region.Arrangements);
  }

  [Fact]
  public void AddRegion_WithATakenIdOrNameIgnoringCase_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithDomainRegion();

    // When / Then
    Assert.Throws<DomainRuleException>(() => AddRectangle(system, DomainId, "Other", null));
    Assert.Throws<DomainRuleException>(() => AddRectangle(system, OrdersId, "DOMAIN", null));
    Assert.Single(system.Regions);
  }

  [Fact]
  public void AddRegion_WithABlankName_Throws()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => AddRectangle(system, DomainId, " ", null));
    Assert.Empty(system.Regions);
  }

  [Fact]
  public void AddRegion_InsideAnother_SetsItsParent()
  {
    // Given
    SoftwareSystem system = SystemWithDomainRegion();

    // When
    AddRectangle(system, OrdersId, "Orders", DomainId);

    // Then
    Assert.Equal(DomainId, system.Regions[1].ParentId);
    Assert.Throws<DomainRuleException>(() => AddRectangle(system, ItemId.Parse("lost"), "Lost", ItemId.Parse("missing")));
  }

  private static SoftwareSystem SystemWithDomainRegion()
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    AddRectangle(system, DomainId, "Domain", null);

    return system;
  }

  private static void AddRectangle(SoftwareSystem system, ItemId id, string name, ItemId? parentId)
  {
    system.AddRegion(new Region(id, name, Pink, MapLevelKey.ForSystem()) { Shape = RegionShape.Rectangle, ParentId = parentId });
  }
}
