using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning;

/// <summary>
/// A small system with regions to lay plans over: "domain", split into "first" and "second", with orders
/// in it; "ui"; and "ring", which is hollow.
/// </summary>
internal static class RegionPlans
{
  public static readonly ItemId DomainId = ItemId.Parse("domain");
  public static readonly ItemId UiId = ItemId.Parse("ui");
  public static readonly ItemId RingId = ItemId.Parse("ring");
  public static readonly ItemId FirstId = ItemId.Parse("first");
  public static readonly ItemId SecondId = ItemId.Parse("second");
  public static readonly RegionColor Green = RegionColor.Parse("#A8DDB5");
  public static readonly PlacedNode Orders = PlacedNode.ForComponent(ItemId.Parse("orders"));
  public static readonly PlacedNode Billing = PlacedNode.ForComponent(ItemId.Parse("billing"));

  public static SoftwareSystem Shop()
  {
    SoftwareSystem system = OverlayMergeTests.Shop();
    system.AddBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"), "Api", null, null);
    system.AddRegion(new Region(DomainId, "Domain", Green, MapLevelKey.ForSystem()) { Shape = RegionShape.Circle, Nodes = new[] { Orders } });
    system.AddRegion(new Region(UiId, "Ui", Green, MapLevelKey.ForSystem()) { Shape = RegionShape.Circle });
    system.AddRegion(new Region(RingId, "Ring", Green, MapLevelKey.ForSystem()) { Shape = RegionShape.Circle, IsHollow = true });
    system.AddSubRegion(new Region(FirstId, "First", Green, MapLevelKey.ForSystem()) { ParentId = DomainId });
    system.AddSubRegion(new Region(SecondId, "Second", Green, MapLevelKey.ForSystem()) { ParentId = DomainId });
    return system;
  }
}
