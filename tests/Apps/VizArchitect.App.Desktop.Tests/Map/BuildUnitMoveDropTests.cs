using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class BuildUnitMoveDropTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly BuildUnitRef Api = new BuildUnitRef(OrdersId, ItemId.Parse("api"));
  private static readonly BuildUnitRef Shared = new BuildUnitRef(BillingId, ItemId.Parse("shared"));

  [Fact]
  public void TargetOf_VisitingBuildUnitOnEmptySpace_GivesTheViewedComponent()
  {
    // Given
    MapBoxViewModel billing = ComponentBox(BillingId, "Billing", BuildUnitBox(Shared, "Shared"));
    MapBoxViewModel shared = billing.Children[0];
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { billing };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    Point releasePoint = placements.All[billing.Key].BottomRight + new Vector(500, 500);

    // When
    ItemId? target = BuildUnitMoveDrop.TargetOf(new[] { shared }, new[] { Shared }, releasePoint, placements, boxes, OrdersId);

    // Then
    Assert.Equal(OrdersId, target);
  }

  [Fact]
  public void TargetOf_OwnBuildUnitIntoAnotherComponentsBox_GivesThatComponent()
  {
    // Given
    MapBoxViewModel api = new MapBoxViewModel(Api.Id, "Orders API");
    MapBoxViewModel billing = ComponentBox(BillingId, "Billing", BuildUnitBox(Shared, "Shared"));
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { api, billing };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    placements.Move(billing.Key, new Point(600, 0));
    Rect billingSpot = placements.All[billing.Key];
    Point releasePoint = new Point(billingSpot.Right - 2, billingSpot.Bottom - 2);

    // When
    ItemId? target = BuildUnitMoveDrop.TargetOf(new[] { api }, new[] { Api }, releasePoint, placements, boxes, OrdersId);

    // Then
    Assert.Equal(BillingId, target);
  }

  [Fact]
  public void TargetOf_NestedComponentBoxes_GivesTheSmallest()
  {
    // Given
    ItemId paymentsId = ItemId.Parse("payments");
    MapBoxViewModel billing = ComponentBox(BillingId, "Billing", ComponentBoxDto(paymentsId, "Payments"));
    MapBoxViewModel api = new MapBoxViewModel(Api.Id, "Orders API");
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { api, billing };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    placements.Move(billing.Key, new Point(600, 0));
    Point releasePoint = placements.All[billing.Children[0].Key].Center;

    // When
    ItemId? target = BuildUnitMoveDrop.TargetOf(new[] { api }, new[] { Api }, releasePoint, placements, boxes, OrdersId);

    // Then
    Assert.Equal(paymentsId, target);
  }

  [Fact]
  public void TargetOf_OwnBuildUnitOnEmptySpace_GivesNothing()
  {
    // Given
    MapBoxViewModel api = new MapBoxViewModel(Api.Id, "Orders API");
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { api };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    Point releasePoint = placements.All[api.Key].BottomRight + new Vector(500, 500);

    // When
    ItemId? target = BuildUnitMoveDrop.TargetOf(new[] { api }, new[] { Api }, releasePoint, placements, boxes, OrdersId);

    // Then
    Assert.Null(target);
  }

  [Fact]
  public void TargetOf_DraggedWithAPackage_GivesNothing()
  {
    // Given
    MapBoxViewModel billing = ComponentBox(BillingId, "Billing", BuildUnitBox(Shared, "Shared"));
    MapBoxViewModel shared = billing.Children[0];
    MapBoxViewModel json = MapBoxViewModel.ForCode(PackageBox("json@1.0.0", "Json"));
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { billing, json };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    Point releasePoint = placements.All[billing.Key].BottomRight + new Vector(500, 500);

    // When
    ItemId? target = BuildUnitMoveDrop.TargetOf(new[] { shared, json }, null, releasePoint, placements, boxes, OrdersId);

    // Then
    Assert.Null(target);
  }

  [Fact]
  public void TargetOf_DroppedOnAnotherBuildUnit_GivesNothing()
  {
    // Given
    MapBoxViewModel api = new MapBoxViewModel(Api.Id, "Orders API");
    MapBoxViewModel billing = ComponentBox(BillingId, "Billing", BuildUnitBox(Shared, "Shared"));
    MapBoxViewModel shared = billing.Children[0];
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { api, billing };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    Point releasePoint = placements.All[api.Key].Center;

    // When
    ItemId? target = BuildUnitMoveDrop.TargetOf(new[] { shared }, new[] { Shared }, releasePoint, placements, boxes, OrdersId);

    // Then
    Assert.Null(target);
  }

  private static MapBoxViewModel ComponentBox(ItemId componentId, string name, params CodeBoxDto[] children)
  {
    return MapBoxViewModel.ForCode(ComponentBoxDto(componentId, name, children));
  }

  private static CodeBoxDto ComponentBoxDto(ItemId componentId, string name, params CodeBoxDto[] children)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(componentId));
    return new CodeBoxDto(box, name, "«component»", null, CodeOwnership.OtherOwned, true, children.Length > 0, false, children, null, null, false);
  }

  private static CodeBoxDto BuildUnitBox(BuildUnitRef buildUnit, string name)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id));
    return new CodeBoxDto(box, name, "«build unit»", null, CodeOwnership.OtherOwned, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  private static CodeBoxDto PackageBox(string key, string name)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(key));
    return new CodeBoxDto(box, name, "«package»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }
}
