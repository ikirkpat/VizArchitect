using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class RegionDropTests
{
  private static readonly string OuterKey = RegionBoxes.KeyOf("outer");
  private static readonly string InnerKey = RegionBoxes.KeyOf("inner");

  [Fact]
  public void TargetOf_WithNestedRegions_IsTheInnermostUnderThePointer()
  {
    // Given
    MapBoxViewModel orders = OrdersBox();
    MapBoxViewModel inner = RegionOf(RegionBoxes.Circle("inner"));
    MapBoxViewModel outer = RegionOf(RegionBoxes.Circle("outer"), inner);
    MapBoxViewModel[] boxes = { orders, outer };
    BoxPlacements placements = PlacementsOf(boxes);

    // When
    RegionDropTarget? overInner = RegionDrop.TargetOf(new[] { orders }, CenterOf(placements, InnerKey), placements, boxes);
    RegionDropTarget? overOuter = RegionDrop.TargetOf(new[] { orders }, placements.Regions.Names[OuterKey].Center, placements, boxes);

    // Then
    Assert.Equal(new RegionDropTarget(InnerKey), overInner);
    Assert.Equal(new RegionDropTarget(OuterKey), overOuter);
  }

  [Fact]
  public void TargetOf_ANodeOverAMiddle_IsNoRegion()
  {
    // Given
    MapBoxViewModel orders = OrdersBox();
    RegionLookDto hollow = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(), null, null);
    MapBoxViewModel ring = RegionOf(RegionBoxes.WithLook("outer", hollow));
    MapBoxViewModel[] boxes = { orders, ring };
    BoxPlacements placements = PlacementsOf(boxes);

    // When
    RegionDropTarget? target = RegionDrop.TargetOf(new[] { orders }, CenterOf(placements, OuterKey), placements, boxes);

    // Then
    Assert.Null(target);
  }

  [Fact]
  public void TargetOf_ARegionOverAnEmptyMiddle_IsThatMiddle()
  {
    // Given
    RegionLookDto hollow = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(), null, null);
    MapBoxViewModel ring = RegionOf(RegionBoxes.WithLook("outer", hollow));
    MapBoxViewModel core = RegionOf(RegionBoxes.Circle("inner"));
    MapBoxViewModel[] boxes = { ring, core };
    BoxPlacements placements = PlacementsOf(boxes);

    // When
    RegionDropTarget? overTheMiddle = RegionDrop.TargetOf(new[] { core }, CenterOf(placements, OuterKey), placements, boxes);
    RegionDropTarget? overTheBand = RegionDrop.TargetOf(new[] { core }, placements.Regions.Names[OuterKey].Center, placements, boxes);

    // Then
    Assert.Equal(new RegionDropTarget(OuterKey, RegionDropPlace.Middle), overTheMiddle);
    Assert.Equal(new RegionDropTarget(OuterKey), overTheBand);
  }

  [Fact]
  public void TargetOf_AnInnerLayer_StaysOverItsMiddleAndLeavesElsewhere()
  {
    // Given
    RegionLookDto hollow = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(), null, ItemId.Parse("inner"));
    MapBoxViewModel ring = RegionOf(RegionBoxes.WithLook("outer", hollow));
    MapBoxViewModel core = RegionOf(RegionBoxes.Circle("inner"));
    MapBoxViewModel[] boxes = { ring, core };
    BoxPlacements placements = PlacementsOf(boxes);
    Point outside = placements.All[OuterKey].BottomRight + new Vector(300, 300);

    // When
    RegionDropTarget? overItsMiddle = RegionDrop.TargetOf(new[] { core }, CenterOf(placements, OuterKey), placements, boxes);
    RegionDropTarget? away = RegionDrop.TargetOf(new[] { core }, outside, placements, boxes);

    // Then
    Assert.Null(overItsMiddle);
    Assert.Equal(new RegionDropTarget(null), away);
  }

  [Fact]
  public void TargetOf_ASubRegionInsideItsRegion_IsANewOrder()
  {
    // Given
    MapBoxViewModel first = SubRegionOf("first", 1);
    MapBoxViewModel second = SubRegionOf("second", 2);
    MapBoxViewModel third = SubRegionOf("third", 3);
    RegionLookDto solid = new RegionLookDto(RegionShape.Rectangle, false, RegionBoxes.Color, new RegionArrangementDto(), null, null);
    MapBoxViewModel outer = RegionOf(RegionBoxes.WithLook("outer", solid), first, second, third);
    MapBoxViewModel[] boxes = { outer };
    BoxPlacements placements = PlacementsOf(boxes);
    Rect secondSpot = placements.All[second.Key];
    Point pastTheSecond = new Point(secondSpot.Right - 5, secondSpot.Center.Y);
    Point startOfTheFirst = new Point(placements.All[first.Key].Left + 5, secondSpot.Center.Y);

    // When
    RegionDropTarget? later = RegionDrop.TargetOf(new[] { first }, pastTheSecond, placements, boxes);
    RegionDropTarget? toTheFront = RegionDrop.TargetOf(new[] { third }, startOfTheFirst, placements, boxes);
    RegionDropTarget? overItself = RegionDrop.TargetOf(new[] { second }, secondSpot.Center, placements, boxes);
    RegionDropTarget? outside = RegionDrop.TargetOf(new[] { first }, placements.All[OuterKey].BottomRight + new Vector(300, 300), placements, boxes);

    // Then
    Assert.Equal(new RegionDropTarget(OuterKey, RegionDropPlace.Order, second.Key), later);
    Assert.Equal(new RegionDropTarget(OuterKey, RegionDropPlace.Order), toTheFront);
    Assert.Null(overItself);
    Assert.Equal(new RegionDropTarget(null), outside);
  }

  [Fact]
  public void TargetOf_OutsideItsOwnRegion_TakesItOut()
  {
    // Given
    MapBoxViewModel orders = OrdersBox();
    MapBoxViewModel region = RegionOf(RegionBoxes.Circle("outer"), orders);
    MapBoxViewModel[] boxes = { region };
    BoxPlacements placements = PlacementsOf(boxes);
    Point outside = placements.All[OuterKey].BottomRight + new Vector(300, 300);

    // When
    RegionDropTarget? target = RegionDrop.TargetOf(new[] { orders }, outside, placements, boxes);

    // Then
    Assert.Equal(new RegionDropTarget(null), target);
  }

  [Fact]
  public void TargetOf_InTheRegionItsInAlready_IsNothingToChange()
  {
    // Given
    MapBoxViewModel orders = OrdersBox();
    MapBoxViewModel region = RegionOf(RegionBoxes.Circle("outer"), orders);
    MapBoxViewModel[] boxes = { region };
    BoxPlacements placements = PlacementsOf(boxes);

    // When
    RegionDropTarget? node = RegionDrop.TargetOf(new[] { orders }, CenterOf(placements, OuterKey), placements, boxes);
    RegionDropTarget? itself = RegionDrop.TargetOf(new[] { region }, CenterOf(placements, OuterKey), placements, boxes);

    // Then
    Assert.Null(node);
    Assert.Null(itself);
  }

  private static BoxPlacements PlacementsOf(IReadOnlyList<MapBoxViewModel> boxes)
  {
    BoxPlacements placements = new BoxPlacements();
    placements.Sync(boxes);
    return placements;
  }

  private static Point CenterOf(BoxPlacements placements, string regionKey) => placements.Regions.Outlines[regionKey].Pose.Center;

  private static MapBoxViewModel RegionOf(CodeBoxDto region, params MapBoxViewModel[] children) => MapBoxViewModel.ForRegion(region, null, children);

  private static MapBoxViewModel SubRegionOf(string id, int order)
  {
    RegionLookDto look = new RegionLookDto(null, false, RegionBoxes.Color, new RegionArrangementDto(), order, null);
    return RegionOf(RegionBoxes.WithLook(id, look));
  }

  private static MapBoxViewModel OrdersBox()
  {
    CodeOwnerRef owner = CodeOwnerRef.ForComponent(ItemId.Parse("orders"));
    return MapBoxViewModel.ForCode(RegionBoxes.Box(owner, "Orders"));
  }
}
