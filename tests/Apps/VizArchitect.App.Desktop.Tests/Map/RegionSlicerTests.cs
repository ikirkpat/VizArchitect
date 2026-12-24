using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class RegionSlicerTests
{
  private static readonly Point Center = new Point(0, 0);

  [Fact]
  public void SlicesOf_EqualShares_HaveEqualAreaInALongRectangle()
  {
    // Given
    RegionOutline region = Rectangle(800, 200);
    IReadOnlyList<SliceNeed> order = Enumerable.Range(0, 5).Select(_ => new SliceNeed(0.2, 100)).ToList();

    // When
    RegionSlices slices = RegionSlicer.SlicesOf(region, order, 0);

    // Then
    double fifth = region.Area / 5;
    Assert.All(slices.Slices, slice => Assert.Equal(fifth, slice.Area, 0));
  }

  [Fact]
  public void SlicesOf_StartAtTheTopAndGoClockwiseInOrder()
  {
    // Given
    RegionOutline region = Circle(400);
    IReadOnlyList<SliceNeed> order = Enumerable.Range(0, 4).Select(_ => new SliceNeed(0.25, 100)).ToList();

    // When
    RegionSlices slices = RegionSlicer.SlicesOf(region, order, 0);

    // Then
    Assert.True(slices.Slices[0].Contains(new Point(100, -100)));
    Assert.True(slices.Slices[1].Contains(new Point(100, 100)));
    Assert.True(slices.Slices[2].Contains(new Point(-100, 100)));
    Assert.True(slices.Slices[3].Contains(new Point(-100, -100)));
  }

  [Fact]
  public void SlicesOf_AHollowRegion_LeavesTheMiddleOut()
  {
    // Given
    RegionOutline middle = RegionOutline.ForShape(RegionShape.Circle, new Size(200, 200), Center, 0);
    RegionOutline ring = RegionOutline.ForShape(RegionShape.Circle, new Size(400, 400), Center, 0).WithMiddle(middle);

    // When
    RegionSlices slices = RegionSlicer.SlicesOf(ring, new[] { new SliceNeed(0.5, 100) }, 0);

    // Then
    Assert.True(slices.Slices[0].Contains(new Point(150, 0)));
    Assert.False(slices.Slices[0].Contains(new Point(50, 0)));
  }

  [Fact]
  public void SlicesOf_WithNoShare_TakesOnlyWhatItNeedsAndLeavesFreeSpaceLast()
  {
    // Given
    RegionOutline region = Circle(400);
    double need = 40000;

    // When
    RegionSlices slices = RegionSlicer.SlicesOf(region, new[] { new SliceNeed(null, need) }, 0);

    // Then
    Assert.Equal(need, slices.Slices[0].Area, 0);
    Assert.NotNull(slices.Free);
    Assert.Equal(region.Area - need, slices.Free.Area, 0);
    Assert.True(slices.Free.Contains(new Point(-100, -100)));
  }

  [Fact]
  public void SlicesOf_ASolidRectangle_PutsThreeInALineThenStartsANewOne()
  {
    // Given
    RegionOutline region = Rectangle(600, 400);
    IReadOnlyList<SliceNeed> order = Enumerable.Range(0, 6).Select(_ => new SliceNeed(1.0 / 6, 100)).ToList();

    // When
    RegionSlices slices = RegionSlicer.SlicesOf(region, order, 0);

    // Then
    Assert.Equal(new Rect(-300, -200, 200, 200), BoundsOf(slices.Slices[0]));
    Assert.Equal(new Rect(100, -200, 200, 200), BoundsOf(slices.Slices[2]));
    Assert.Equal(new Rect(-300, 0, 200, 200), BoundsOf(slices.Slices[3]));
    Assert.Equal(new Rect(100, 0, 200, 200), BoundsOf(slices.Slices[5]));
  }

  [Fact]
  public void SlicesOf_ASolidRectangle_PutsFreeSpaceAfterTheLastOne()
  {
    // Given
    RegionOutline region = Rectangle(600, 400);
    SliceNeed quarter = new SliceNeed(0.25, 100);

    // When
    RegionSlices two = RegionSlicer.SlicesOf(region, new[] { quarter, quarter }, 0);
    RegionSlices three = RegionSlicer.SlicesOf(region, new[] { quarter, quarter, quarter }, 0);

    // Then
    Assert.Equal(new Rect(0, -200, 300, 400), BoundsOf(two.Free!));
    Assert.Equal(new Rect(-300, 100, 600, 100), BoundsOf(three.Free!));
  }

  [Fact]
  public void ShareAt_TheBorderBetweenTwoLines_ResizesBothLinesAndKeepsTheirProportions()
  {
    // Given
    RegionOutline region = Rectangle(600, 400);
    IReadOnlyList<SliceNeed> order = Enumerable.Range(0, 6).Select(_ => new SliceNeed(1.0 / 6, 100)).ToList();
    Point lower = new Point(50, 100);

    // When
    IReadOnlyList<double?> shares = RegionSlicer.ShareAt(region, order, 0, 2, lower);

    // Then
    Assert.All(shares.Take(3), share => Assert.Equal(0.25, share!.Value, 6));
    Assert.All(shares.Skip(3), share => Assert.Equal(0.25 / 3, share!.Value, 6));
  }

  [Fact]
  public void SlicesOf_WhenAShareIsTooSmallForItsNeeds_GrowsSoSharesKeepTheirProportions()
  {
    // Given
    RegionOutline region = Rectangle(400, 400);
    double bigNeed = 100000;
    IReadOnlyList<SliceNeed> order = new[] { new SliceNeed(0.5, 10000), new SliceNeed(0.5, bigNeed) };

    // When
    double growBy = RegionSlicer.SlicesOf(region, order, 0).GrowBy;

    // Then
    RegionSlices grown = RegionSlicer.SlicesOf(Rectangle(401 * growBy, 401 * growBy), order, 0);
    Assert.Equal(1, grown.GrowBy);
    Assert.Equal(grown.Slices[0].Area, grown.Slices[1].Area, 0);
    Assert.InRange(grown.Slices[1].Area, bigNeed, bigNeed * 1.02);
  }

  [Fact]
  public void SlicesOf_WhenNeedsDontFit_SaysHowMuchTheRegionMustGrow()
  {
    // Given
    RegionOutline middle = Rectangle(100, 100);
    RegionOutline region = Rectangle(200, 200).WithMiddle(middle);
    double need = 40000;

    // When
    RegionSlices slices = RegionSlicer.SlicesOf(region, new[] { new SliceNeed(null, need) }, 0);

    // Then
    RegionOutline grown = Rectangle(200 * slices.GrowBy, 200 * slices.GrowBy).WithMiddle(middle);
    Assert.Equal(need, grown.Area, 0);
  }

  [Fact]
  public void SlicesOf_ASlice_CutsItIntoNarrowerSlices()
  {
    // Given
    RegionOutline region = RegionOutline.ForShape(RegionShape.Circle, new Size(400, 400), Center, 0);
    RegionOutline half = region.SliceOf(0, region.Area / 2);
    IReadOnlyList<SliceNeed> order = new[] { new SliceNeed(0.5, 100), new SliceNeed(0.5, 100) };

    // When
    RegionSlices slices = RegionSlicer.SlicesOf(half, order, 0);

    // Then
    Assert.All(slices.Slices, slice => Assert.Equal(90, slice.Sweep, 1));
    Assert.Equal(90, slices.Slices[1].Start, 1);
  }

  [Fact]
  public void ShareAt_ABorderDraggedPastItsNeeds_StopsThere()
  {
    // Given
    RegionOutline region = Circle(400);
    SliceNeed first = new SliceNeed(0.5, 40000);
    SliceNeed second = new SliceNeed(0.5, 40000);
    IReadOnlyList<SliceNeed> order = new[] { first, second };
    Point nearTheTop = new Point(10, -190);

    // When
    IReadOnlyList<double?> shares = RegionSlicer.ShareAt(region, order, 0, 0, nearTheTop);

    // Then
    Assert.Equal(first.Area / region.Area, shares[0]!.Value, 3);
    Assert.Equal(1 - (first.Area / region.Area), shares[1]!.Value, 3);
  }

  private static RegionOutline Circle(double across)
  {
    return RegionOutline.ForShape(RegionShape.Circle, new Size(across, across), Center, 0);
  }

  private static RegionOutline Rectangle(double width, double height)
  {
    return RegionOutline.ForShape(RegionShape.Rectangle, new Size(width, height), Center, 0);
  }

  private static Rect BoundsOf(RegionOutline outline)
  {
    IReadOnlyList<Point> edge = outline.Edges()[0];
    Point topLeft = new Point(Math.Round(edge.Min(corner => corner.X), 6), Math.Round(edge.Min(corner => corner.Y), 6));
    Point bottomRight = new Point(Math.Round(edge.Max(corner => corner.X), 6), Math.Round(edge.Max(corner => corner.Y), 6));

    return new Rect(topLeft, bottomRight);
  }
}
