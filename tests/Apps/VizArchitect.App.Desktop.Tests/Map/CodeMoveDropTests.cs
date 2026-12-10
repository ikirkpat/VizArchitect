using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class CodeMoveDropTests
{
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));

  [Fact]
  public void TargetOf_AClassDroppedOnANamespace_GivesThatNamespace()
  {
    // Given
    MapBoxViewModel order = MapBoxViewModel.ForCode(Box("T:Shop.Order", "Order", CodeNodeKind.Type));
    MapBoxViewModel billing = MapBoxViewModel.ForCode(Box("N:Billing", "Billing", CodeNodeKind.Namespace));
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { order, billing };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    placements.Move(billing.Key, new Point(400, 0));
    Point releasePoint = placements.All[billing.Key].Center;
    placements.Move(order.Key, releasePoint);

    // When
    string? target = CodeMoveDrop.TargetOf(new[] { order }, releasePoint, placements, boxes);

    // Then
    Assert.Equal(billing.Key, target);
  }

  [Fact]
  public void TargetOf_DroppedOnEmptySpace_GivesNothing()
  {
    // Given
    MapBoxViewModel order = MapBoxViewModel.ForCode(Box("T:Shop.Order", "Order", CodeNodeKind.Type));
    MapBoxViewModel billing = MapBoxViewModel.ForCode(Box("N:Billing", "Billing", CodeNodeKind.Namespace));
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { order, billing };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    Point releasePoint = placements.All[billing.Key].BottomRight + new Vector(500, 500);

    // When
    string? target = CodeMoveDrop.TargetOf(new[] { order }, releasePoint, placements, boxes);

    // Then
    Assert.Null(target);
  }

  [Fact]
  public void TargetOf_DroppedInsideTheBoxItIsAlreadyIn_GivesNothing()
  {
    // Given
    CodeBoxDto orderBox = Box("T:Shop.Order", "Order", CodeNodeKind.Type);
    MapBoxViewModel shop = MapBoxViewModel.ForCode(Box("N:Shop", "Shop", CodeNodeKind.Namespace, orderBox));
    MapBoxViewModel order = shop.Children[0];
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { shop };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    Point releasePoint = placements.All[shop.Key].Center;

    // When
    string? target = CodeMoveDrop.TargetOf(new[] { order }, releasePoint, placements, boxes);

    // Then
    Assert.Null(target);
  }

  [Fact]
  public void TargetOf_SeveralClassesDroppedOnANamespace_GivesThatNamespace()
  {
    // Given
    MapBoxViewModel order = MapBoxViewModel.ForCode(Box("T:Shop.Order", "Order", CodeNodeKind.Type));
    MapBoxViewModel cart = MapBoxViewModel.ForCode(Box("T:Shop.Cart", "Cart", CodeNodeKind.Type));
    MapBoxViewModel billing = MapBoxViewModel.ForCode(Box("N:Billing", "Billing", CodeNodeKind.Namespace));
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { order, cart, billing };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    placements.Move(billing.Key, new Point(600, 0));
    Point releasePoint = placements.All[billing.Key].Center;
    placements.Move(order.Key, releasePoint);

    // When
    string? target = CodeMoveDrop.TargetOf(new[] { order, cart }, releasePoint, placements, boxes);

    // Then
    Assert.Equal(billing.Key, target);
  }

  [Fact]
  public void TargetOf_AClassAndABuildUnitDragged_GivesNothing()
  {
    // Given
    CodeBoxDto apiDto = new CodeBoxDto(CodeBoxRef.ForOwner(Api), "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    MapBoxViewModel api = MapBoxViewModel.ForCode(apiDto);
    MapBoxViewModel order = MapBoxViewModel.ForCode(Box("T:Shop.Order", "Order", CodeNodeKind.Type));
    MapBoxViewModel billing = MapBoxViewModel.ForCode(Box("N:Billing", "Billing", CodeNodeKind.Namespace));
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { api, order, billing };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    placements.Move(billing.Key, new Point(600, 0));
    Point releasePoint = placements.All[billing.Key].Center;

    // When
    string? target = CodeMoveDrop.TargetOf(new[] { order, api }, releasePoint, placements, boxes);

    // Then
    Assert.Null(target);
  }

  [Fact]
  public void TargetOf_ABuildUnitDragged_GivesNothing()
  {
    // Given
    CodeBoxDto apiDto = new CodeBoxDto(CodeBoxRef.ForOwner(Api), "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    MapBoxViewModel api = MapBoxViewModel.ForCode(apiDto);
    MapBoxViewModel billing = MapBoxViewModel.ForCode(Box("N:Billing", "Billing", CodeNodeKind.Namespace));
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { api, billing };
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    placements.Move(billing.Key, new Point(400, 0));
    Point releasePoint = placements.All[billing.Key].Center;

    // When
    string? target = CodeMoveDrop.TargetOf(new[] { api }, releasePoint, placements, boxes);

    // Then
    Assert.Null(target);
  }

  private static CodeBoxDto Box(string key, string name, CodeNodeKind kind, params CodeBoxDto[] children)
  {
    CodeBoxRef box = CodeBoxRef.ForNode(Api, CodeKey.Parse(key));
    return new CodeBoxDto(box, name, "«" + kind.ToString().ToLowerInvariant() + "»", kind, CodeOwnership.Viewed, true, children.Length > 0, false, children, null, null, false);
  }
}
