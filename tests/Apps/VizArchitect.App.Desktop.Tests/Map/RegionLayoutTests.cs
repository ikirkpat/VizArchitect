using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class RegionLayoutTests
{
  private const string RegionKey = "region";
  private static readonly Size BoxSize = new Size(180, 60);
  private static readonly Size NameSize = new Size(110, 34);
  private static readonly Point Center = new Point(500, 400);

  [Theory]
  [InlineData(RegionShape.Circle, 1)]
  [InlineData(RegionShape.Circle, 14)]
  [InlineData(RegionShape.Rectangle, 9)]
  [InlineData(RegionShape.Triangle, 5)]
  public void PlaceContents_InABand_KeepsEveryBoxInsideItWithNoOverlaps(RegionShape shape, int boxes)
  {
    // Given
    RegionToPlace band = new RegionToPlace(RegionKey, shape, NameSize, IsHollow: true, Boxes: Boxes("b", boxes));

    // When
    RegionPlacements placements = RegionLayout.PlaceContents(band, Center);

    // Then
    AssertHeldWithNoOverlaps(placements, band);
  }

  [Theory]
  [InlineData(RegionShape.Circle, true)]
  [InlineData(RegionShape.Circle, false)]
  [InlineData(RegionShape.Rectangle, true)]
  [InlineData(RegionShape.Rectangle, false)]
  [InlineData(RegionShape.Hexagon, true)]
  public void PlaceContents_InASlice_KeepsEveryBoxInsideItWithNoOverlaps(RegionShape shape, bool isHollow)
  {
    // Given
    IReadOnlyList<RegionToPlace> slices = new[] { SubRegion("s1", 1), SubRegion("s2", 6), SubRegion("s3", 3) };
    RegionToPlace region = new RegionToPlace(RegionKey, shape, NameSize, IsHollow: isHollow, SubRegions: slices);

    // When
    RegionPlacements placements = RegionLayout.PlaceContents(region, Center);

    // Then
    Assert.All(slices, slice => AssertHeldWithNoOverlaps(placements, slice));
  }

  [Fact]
  public void PlaceContents_Size_OnceTurned_IsTheSameAtEveryAngle()
  {
    // Given
    RegionToPlace turned = new RegionToPlace(RegionKey, RegionShape.Rectangle, NameSize, Rotation: 10, Boxes: Boxes("b", 5));
    RegionToPlace turnedFurther = turned with { Rotation = 80 };

    // When
    Size size = FittedSizeOf(turned);
    Size furtherSize = FittedSizeOf(turnedFurther);

    // Then
    Assert.Equal(size, furtherSize);
  }

  [Fact]
  public void PlaceContents_Size_OfASolidRegionThatIsntTurned_IsTighterThanATurnedOne()
  {
    // Given
    RegionToPlace straight = new RegionToPlace(RegionKey, RegionShape.Rectangle, NameSize, Boxes: Boxes("b", 6));
    RegionToPlace turned = straight with { Rotation = 10 };

    // When
    Size straightSize = FittedSizeOf(straight);
    Size turnedSize = FittedSizeOf(turned);

    // Then
    Assert.True(straightSize.Height < turnedSize.Height * 0.6);
    AssertHeldWithNoOverlaps(RegionLayout.PlaceContents(straight, Center), straight);
    AssertHeldWithNoOverlaps(RegionLayout.PlaceContents(turned, Center), turned);
  }

  [Theory]
  [InlineData(RegionShape.Circle, true)]
  [InlineData(RegionShape.Rectangle, false)]
  public void PlaceContents_WithEqualShares_MakesEveryPartEqual(RegionShape shape, bool isHollow)
  {
    // Given
    IReadOnlyList<RegionToPlace> parts = Enumerable.Range(1, 4)
      .Select(index => SubRegion($"s{index}", index * 2) with { Share = 0.25 })
      .ToList();
    RegionToPlace region = new RegionToPlace(RegionKey, shape, NameSize, IsHollow: isHollow, SubRegions: parts);

    // When
    RegionPlacements placements = RegionLayout.PlaceContents(region, Center);

    // Then
    double first = placements.Outlines["s1"].Area;
    Assert.All(parts, part => Assert.InRange(placements.Outlines[part.Key].Area, first * 0.999, first * 1.001));
    Assert.All(parts, part => AssertHeldWithNoOverlaps(placements, part));
  }

  [Fact]
  public void PlaceContents_WhenTurned_TurnsPlacesButKeepsBoxesUpright()
  {
    // Given
    RegionToPlace turned = new RegionToPlace(RegionKey, RegionShape.Rectangle, NameSize, Rotation: 30, Boxes: Boxes("b", 4));
    RegionToPlace turnedFurther = turned with { Rotation = 90 };
    Point before = RegionLayout.PlaceContents(turned, Center).Boxes["b0"].Center;

    // When
    Rect after = RegionLayout.PlaceContents(turnedFurther, Center).Boxes["b0"];

    // Then
    Point expected = RegionGeometry.Turn(before, Center, 60);
    Assert.Equal(expected.X, after.Center.X, 3);
    Assert.Equal(expected.Y, after.Center.Y, 3);
    Assert.Equal(BoxSize, after.Size);
  }

  [Fact]
  public void PlaceContents_WithSubRegions_PutsPlacedNodesAndFreeRegionsInTheFreeSpace()
  {
    // Given
    RegionToPlace nested = new RegionToPlace("nested", RegionShape.Rectangle, NameSize);
    RegionToPlace region = new RegionToPlace(
      RegionKey,
      RegionShape.Circle,
      NameSize,
      IsHollow: true,
      Boxes: Boxes("b", 2),
      Regions: new[] { nested },
      SubRegions: new[] { SubRegion("s1", 2), SubRegion("s2", 2) });

    // When
    RegionPlacements placements = RegionLayout.PlaceContents(region, Center);

    // Then
    IReadOnlyList<Point> spots = new[] { placements.Boxes["b0"].Center, placements.Boxes["b1"].Center, placements.Outlines["nested"].Pose.Center };
    Assert.All(spots, spot => Assert.True(placements.Outlines[RegionKey].Contains(spot)));
    Assert.All(spots, spot => Assert.False(placements.Outlines["s1"].Contains(spot)));
    Assert.All(spots, spot => Assert.False(placements.Outlines["s2"].Contains(spot)));
  }

  [Fact]
  public void PlaceContents_InADividedRectangle_FitsNodesBelowARegionWithASavedSpot()
  {
    // Given
    Size saved = new Size(700, 1400);
    Point offset = new Point(0, 450);
    RegionToPlace nested = new RegionToPlace("nested", RegionShape.Rectangle, NameSize, Offset: offset);
    RegionToPlace region = new RegionToPlace(
      RegionKey,
      RegionShape.Rectangle,
      NameSize,
      Size: saved,
      Boxes: Boxes("b", 2),
      Regions: new[] { nested },
      SubRegions: new[] { SubRegion("s1", 1), SubRegion("s2", 1), SubRegion("s3", 1) });

    // When
    RegionPlacements placements = RegionLayout.PlaceContents(region, Center);

    // Then
    double nestedBottom = Center.Y + offset.Y + (placements.Outlines["nested"].Size.Height / 2);
    Assert.Equal(Center + offset, placements.Outlines["nested"].Pose.Center);
    Assert.Equal(saved, placements.Outlines[RegionKey].Size);
    Assert.All(new[] { "b0", "b1" }, key => Assert.True(placements.Boxes[key].Top > nestedBottom));
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void PlaceContents_Size_IsNeverSmallerThanTheContentsWhateverSizeWasSaved(bool isHollow)
  {
    // Given
    RegionToPlace region = new RegionToPlace(
      RegionKey,
      RegionShape.Octagon,
      NameSize,
      IsHollow: isHollow,
      Size: new Size(20, 20),
      Boxes: Boxes("b", 6));

    // When
    Size size = FittedSizeOf(region);

    // Then
    RegionPlacements placements = RegionLayout.PlaceContents(region, Center);
    Assert.Equal(size, placements.Outlines[RegionKey].Size);
    AssertHeldWithNoOverlaps(placements, region);
  }

  [Fact]
  public void PlaceContents_InABand_PutsTheNameAtTheTop()
  {
    // Given
    RegionToPlace band = new RegionToPlace(RegionKey, RegionShape.Circle, NameSize, IsHollow: true, Boxes: Boxes("b", 6));

    // When
    RegionPlacements placements = RegionLayout.PlaceContents(band, Center);

    // Then
    Rect name = placements.Names[RegionKey];
    Assert.Equal(Center.X, name.Center.X, 0);
    Assert.True(name.Center.Y < Center.Y);
  }

  [Fact]
  public void PlaceContents_Size_OfALowWideRectangle_GrowsOnlyAsTallAsItHasTo()
  {
    // Given
    Size saved = new Size(1600, 100);
    RegionToPlace layer = new RegionToPlace(RegionKey, RegionShape.Rectangle, NameSize, Size: saved, Boxes: Boxes("b", 6));

    // When
    Size size = FittedSizeOf(layer);

    // Then
    Assert.Equal(saved.Width, size.Width);
    Assert.True(size.Height > saved.Height);
  }

  [Theory]
  [InlineData(RegionShape.Rectangle)]
  [InlineData(RegionShape.Circle)]
  public void PlaceContents_Size_OfAClosedSolidRegion_IsTheUsualBoxSize(RegionShape shape)
  {
    // Given
    RegionToPlace closed = new RegionToPlace(RegionKey, shape, NameSize, Size: new Size(900, 700), IsClosed: true);

    // When
    Size size = FittedSizeOf(closed);

    // Then
    Assert.Equal(BoxPlacements.BoxSize.Width, size.Width);
    Assert.True(size.Height < 700);
  }

  [Fact]
  public void PlaceContents_Size_OfAClosedHollowRegion_IsAThinBandWithItsName()
  {
    // Given
    Size middle = new Size(300, 300);
    RegionToPlace closed = new RegionToPlace(RegionKey, RegionShape.Circle, NameSize, IsHollow: true, Size: new Size(900, 900), MiddleSize: middle, IsClosed: true);

    // When
    RegionPlacements placements = RegionLayout.PlaceContents(closed, Center);

    // Then
    RegionOutline outline = placements.Outlines[RegionKey];
    Assert.Equal(middle.Width, outline.MiddleOutline!.Size.Width, 0);
    Assert.InRange(outline.Size.Width, middle.Width + (2 * NameSize.Height), 700);
    AssertHeldWithNoOverlaps(placements, closed);
  }

  [Fact]
  public void PlaceContents_WithAClosedInnerLayer_PullsInTheInnerEdgeAndKeepsTheOuter()
  {
    // Given
    Size outerSize = new Size(900, 900);
    RegionToPlace inner = new RegionToPlace("inner", RegionShape.Circle, NameSize, Size: new Size(500, 500));
    RegionToPlace outer = new RegionToPlace(RegionKey, RegionShape.Circle, NameSize, IsHollow: true, Size: outerSize, Middle: inner);

    // When
    RegionPlacements closed = RegionLayout.PlaceContents(outer with { Middle = inner with { IsClosed = true } }, Center);

    // Then
    RegionOutline outline = closed.Outlines[RegionKey];
    Assert.Equal(outerSize.Width, outline.Size.Width, 0);
    Assert.Equal(closed.Outlines["inner"].Size.Width, outline.MiddleOutline!.Size.Width, 0);
    Assert.True(outline.MiddleOutline.Size.Width < 500);
  }

  [Fact]
  public void PlaceContents_AClosedSubRegion_IsOnlyAsBigAsItsName()
  {
    // Given
    RegionToPlace first = SubRegion("first", 0) with { Share = 0.5 };
    RegionToPlace second = SubRegion("second", 0) with { Share = 0.5 };
    RegionToPlace region = new RegionToPlace(RegionKey, RegionShape.Circle, NameSize, Size: new Size(1200, 1200), SubRegions: new[] { first, second });

    // When
    RegionPlacements open = RegionLayout.PlaceContents(region, Center);
    RegionPlacements closed = RegionLayout.PlaceContents(region with { SubRegions = new[] { first with { IsClosed = true }, second } }, Center);

    // Then
    Assert.Equal(open.Outlines[RegionKey].Size.Width, closed.Outlines[RegionKey].Size.Width, 0);
    Assert.True(closed.Outlines["first"].Area < open.Outlines["first"].Area / 2);
    Assert.True(closed.Outlines["second"].Area <= (open.Outlines[RegionKey].Area / 2) + 1);
  }

  private static Size FittedSizeOf(RegionToPlace region) => RegionLayout.PlaceContents(region, Center).Outlines[region.Key].Size;

  private static RegionToPlace SubRegion(string key, int boxes)
  {
    return new RegionToPlace(key, RegionShape.Rectangle, NameSize, Boxes: Boxes(key, boxes));
  }

  private static IReadOnlyList<LayoutBox> Boxes(string prefix, int count)
  {
    return Enumerable.Range(0, count).Select(index => new LayoutBox($"{prefix}{index}", BoxSize)).ToList();
  }

  private static void AssertHeldWithNoOverlaps(RegionPlacements placements, RegionToPlace region)
  {
    RegionOutline outline = placements.Outlines[region.Key];
    List<Rect> rects = region.BoxesInside.Select(box => placements.Boxes[box.Key]).ToList();
    rects.Add(placements.Names[region.Key]);

    foreach (Rect rect in rects)
    {
      Assert.True(outline.Contains(rect.TopLeft));
      Assert.True(outline.Contains(rect.TopRight));
      Assert.True(outline.Contains(rect.BottomLeft));
      Assert.True(outline.Contains(rect.BottomRight));
      Assert.DoesNotContain(rects, other => other != rect && other.Intersects(rect));
    }
  }
}
