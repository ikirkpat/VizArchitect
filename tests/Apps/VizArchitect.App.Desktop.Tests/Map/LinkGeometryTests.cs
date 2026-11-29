using Avalonia;
using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class LinkGeometryTests
{
  [Fact]
  public void LineEnds_StartAndEndOnTheBoxEdgesFacingEachOther()
  {
    // Given
    Rect from = new Rect(0, 0, 100, 50);
    Rect to = new Rect(300, 0, 100, 50);

    // When
    LineEnds ends = LinkGeometry.LineEnds(from, to, 0);

    // Then
    Assert.Equal(new Point(100, 25), ends.Start);
    Assert.Equal(new Point(300, 25), ends.End);
  }

  [Fact]
  public void ArrowHead_PointsAtTheEnd()
  {
    // Given
    LineEnds ends = new LineEnds(new Point(0, 0), new Point(100, 0));

    // When
    ArrowHead head = LinkGeometry.ArrowHead(ends);

    // Then
    Assert.True(head.Left.X < 100 && head.Right.X < 100);
    Assert.Equal(head.Left.X, head.Right.X, 3);
    Assert.Equal(-head.Left.Y, head.Right.Y, 3);
  }

  [Fact]
  public void LineEnds_TwoLinksBetweenTheSameBoxes_AreOffsetSideways()
  {
    // Given
    Rect from = new Rect(0, 0, 100, 50);
    Rect to = new Rect(300, 0, 100, 50);
    double firstOffset = LinkGeometry.SideOffset(0, 2);
    double secondOffset = LinkGeometry.SideOffset(1, 2);

    // When
    LineEnds first = LinkGeometry.LineEnds(from, to, firstOffset);
    LineEnds second = LinkGeometry.LineEnds(from, to, secondOffset);

    // Then
    Assert.NotEqual(first.Start.Y, second.Start.Y);
    Assert.Equal(first.Start.Y, first.End.Y, 3);
    Assert.Equal(second.Start.Y, second.End.Y, 3);
    Assert.Equal(0, LinkGeometry.SideOffset(0, 1));
  }

  [Fact]
  public void LabelSpot_IsTheMiddleOfTheLine()
  {
    // Given
    LineEnds ends = new LineEnds(new Point(0, 0), new Point(100, 40));

    // When
    Point spot = LinkGeometry.LabelSpot(ends);

    // Then
    Assert.Equal(new Point(50, 20), spot);
  }

  [Fact]
  public void IconSpots_SitSideBySideBesideTheBox()
  {
    // Given
    Rect box = new Rect(0, 0, 100, 50);

    // When
    IReadOnlyList<Rect> spots = LinkGeometry.IconSpots(box, 2);

    // Then
    Assert.Equal(2, spots.Count);
    Assert.All(spots, spot => Assert.True(spot.Left >= box.Right));
    Assert.Equal(spots[0].Top, spots[1].Top);
    Assert.True(spots[1].Left >= spots[0].Right);
  }

  [Fact]
  public void IconAt_FindsTheIconUnderThePoint()
  {
    // Given
    IReadOnlyList<Rect> spots = LinkGeometry.IconSpots(new Rect(0, 0, 100, 50), 2);

    // When
    int? second = LinkGeometry.IconAt(spots, spots[1].Center);
    int? none = LinkGeometry.IconAt(spots, new Point(-50, -50));

    // Then
    Assert.Equal(1, second);
    Assert.Null(none);
  }

  [Fact]
  public void IsNearLine_WithinTolerance_IsTrue_FartherIsFalse()
  {
    // Given
    LineEnds line = new LineEnds(new Point(0, 0), new Point(100, 0));

    // When
    bool isNearMiddle = LinkGeometry.IsNearLine(new Point(50, 3), line);
    bool isNearPastTheEnd = LinkGeometry.IsNearLine(new Point(120, 0), line);
    bool isNearFarAbove = LinkGeometry.IsNearLine(new Point(50, 20), line);

    // Then
    Assert.True(isNearMiddle);
    Assert.False(isNearPastTheEnd);
    Assert.False(isNearFarAbove);
  }

  [Fact]
  public void IsInHoverZone_CoversTheBoxTheGapAndTheIcons_ButNotBelowTheIcons()
  {
    // Given
    Rect box = new Rect(0, 0, 100, 50);
    IReadOnlyList<Rect> spots = LinkGeometry.IconSpots(box, 2);
    Point inTheGap = new Point((box.Right + spots[0].Left) / 2, spots[0].Center.Y);
    Point belowTheIcons = new Point(spots[0].Center.X, spots[0].Bottom + 10);

    // When
    bool isOnBox = LinkGeometry.IsInHoverZone(box, spots, box.Center);
    bool isInGap = LinkGeometry.IsInHoverZone(box, spots, inTheGap);
    bool isOnLastIcon = LinkGeometry.IsInHoverZone(box, spots, spots[1].Center);
    bool isBelow = LinkGeometry.IsInHoverZone(box, spots, belowTheIcons);

    // Then
    Assert.True(isOnBox);
    Assert.True(isInGap);
    Assert.True(isOnLastIcon);
    Assert.False(isBelow);
  }

  [Fact]
  public void LabelSpot_ForSideBySideLines_SpreadsTheLabelsAlongTheirLines()
  {
    // Given
    LineEnds line = new LineEnds(new Point(0, 0), new Point(0, 90));

    // When
    Point first = LinkGeometry.LabelSpot(line, 0, 2);
    Point second = LinkGeometry.LabelSpot(line, 1, 2);
    Point only = LinkGeometry.LabelSpot(line, 0, 1);

    // Then
    Assert.Equal(new Point(0, 30), first);
    Assert.Equal(new Point(0, 60), second);
    Assert.Equal(new Point(0, 45), only);
  }

  [Fact]
  public void SelfLoop_GivesALoopBesideTheBoxWithArrowAndLabel()
  {
    // Given
    Rect box = new Rect(0, 0, 100, 60);

    // When
    SelfLoop loop = LinkGeometry.SelfLoop(box);

    // Then
    Assert.Equal(100, loop.Start.X);
    Assert.Equal(100, loop.End.X);
    Assert.True(loop.Start.Y < loop.End.Y);
    Assert.True(loop.OutTop.X > 100 && loop.OutBottom.X > 100);
    Assert.Equal(loop.Start.Y, loop.OutTop.Y);
    Assert.Equal(loop.End.Y, loop.OutBottom.Y);
    ArrowHead head = LinkGeometry.ArrowHead(loop.LastLeg);
    Assert.True(head.Left.X > 100 && head.Right.X > 100);
    Assert.True(loop.LabelSpot.X > loop.OutTop.X);
    Assert.Equal(box.Center.Y, loop.LabelSpot.Y);
  }
}
