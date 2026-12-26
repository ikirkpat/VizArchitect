using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class RegionHandlesTests
{
  private const double Reach = 5;
  private static readonly Point Center = new Point(500, 400);
  private static readonly Size NoLeast = new Size(1, 1);

  [Fact]
  public void HandleAt_FindsTheOuterEdgeInnerEdgeAndAnchor()
  {
    // Given
    RegionOutline middle = RegionOutline.ForShape(RegionShape.Rectangle, new Size(100, 80), Center, 0);
    RegionOutline ring = RegionOutline.ForShape(RegionShape.Rectangle, new Size(400, 300), Center, 0).WithMiddle(middle);

    // When
    RegionHandle? onTheRightSide = RegionHandles.HandleAt(ring, new Point(702, 400), Reach);
    RegionHandle? onACorner = RegionHandles.HandleAt(ring, new Point(700, 550), Reach);
    RegionHandle? onTheMiddle = RegionHandles.HandleAt(ring, new Point(500, 438), Reach);
    RegionHandle? onTheAnchor = RegionHandles.HandleAt(ring, RegionHandles.AnchorOf(ring, Reach), Reach);
    RegionHandle? inTheBand = RegionHandles.HandleAt(ring, new Point(620, 400), Reach);

    // Then
    Assert.Equal(new RegionHandle(RegionHandlePart.OuterEdge, MovesWidth: true), onTheRightSide);
    Assert.Equal(new RegionHandle(RegionHandlePart.OuterEdge, MovesWidth: true, MovesHeight: true), onACorner);
    Assert.Equal(new RegionHandle(RegionHandlePart.InnerEdge, MovesHeight: true), onTheMiddle);
    Assert.Equal(new RegionHandle(RegionHandlePart.Anchor), onTheAnchor);
    Assert.Null(inTheBand);
  }

  [Fact]
  public void HandleAt_OnASubRegion_FindsOnlyItsBorders()
  {
    // Given
    RegionOutline region = RegionOutline.ForShape(RegionShape.Rectangle, new Size(400, 200), Center, 0);
    SliceNeed half = new SliceNeed(0.5, 100);
    IReadOnlyList<RegionOutline> parts = RegionSlicer.SlicesOf(region, new[] { half, half }, 0).Slices;

    // When
    RegionHandle? shared = RegionHandles.BorderAt(region, parts, 0, new Point(500, 350), Reach);
    RegionHandle? sharedFromTheOther = RegionHandles.BorderAt(region, parts, 1, new Point(500, 350), Reach);
    RegionHandle? outerEdge = RegionHandles.BorderAt(region, parts, 0, new Point(300, 350), Reach);
    RegionHandle? aboveIt = RegionHandles.BorderAt(region, parts, 0, RegionHandles.AnchorOf(parts[0], Reach), Reach);

    // Then
    Assert.Equal(new RegionHandle(RegionHandlePart.Border, Border: 0), shared);
    Assert.Equal(new RegionHandle(RegionHandlePart.Border, Border: 0), sharedFromTheOther);
    Assert.Null(outerEdge);
    Assert.Null(aboveIt);
  }

  [Fact]
  public void BorderAt_BetweenSlices_IsTheCutBetweenThem()
  {
    // Given
    RegionOutline region = RegionOutline.ForShape(RegionShape.Circle, new Size(400, 400), Center, 0);
    SliceNeed quarter = new SliceNeed(0.25, 100);
    IReadOnlyList<RegionOutline> parts = RegionSlicer.SlicesOf(region, new[] { quarter, quarter }, 0).Slices;

    // When
    RegionHandle? end = RegionHandles.BorderAt(region, parts, 0, new Point(600, 402), Reach);
    RegionHandle? withFreeSpace = RegionHandles.BorderAt(region, parts, 1, new Point(498, 500), Reach);
    RegionHandle? startOfTheFirst = RegionHandles.BorderAt(region, parts, 0, new Point(500, 300), Reach);

    // Then
    Assert.Equal(new RegionHandle(RegionHandlePart.Border, Border: 0), end);
    Assert.Equal(new RegionHandle(RegionHandlePart.Border, Border: 1), withFreeSpace);
    Assert.Null(startOfTheFirst);
  }

  [Fact]
  public void ResizedBy_FollowsThePointerOnTheSidesThatMove()
  {
    // Given
    RegionOutline turned = RegionOutline.ForShape(RegionShape.Rectangle, new Size(400, 200), Center, 90);
    RegionHandle side = new RegionHandle(RegionHandlePart.OuterEdge, MovesWidth: true);

    // When
    Size size = RegionHandles.ResizedBy(side, turned, new Point(500, 600), new Point(530, 650), NoLeast);

    // Then
    Assert.Equal(500, size.Width, 6);
    Assert.Equal(200, size.Height, 6);
  }

  [Fact]
  public void ResizedBy_NeverGoesBelowTheContents()
  {
    // Given
    RegionOutline region = RegionOutline.ForShape(RegionShape.Rectangle, new Size(400, 300), Center, 0);
    RegionHandle corner = new RegionHandle(RegionHandlePart.OuterEdge, MovesWidth: true, MovesHeight: true);
    Size least = new Size(120, 90);

    // When
    Size size = RegionHandles.ResizedBy(corner, region, new Point(700, 550), new Point(400, 200), least);

    // Then
    Assert.Equal(least, size);
  }

  [Fact]
  public void TurnedTo_FollowsThePointerAroundTheCenter()
  {
    // When
    double straightRight = RegionHandles.TurnedTo(Center, new Point(700, 400), 0);
    double inATurnedRegion = RegionHandles.TurnedTo(Center, new Point(700, 400), 120);

    // Then
    Assert.Equal(90, straightRight, 6);
    Assert.Equal(330, inATurnedRegion, 6);
  }
}
