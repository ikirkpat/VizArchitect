using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class OnionLayoutTests
{
  private const double BandWidth = 50;

  [Fact]
  public void SizeLayers_GivesTouchingLayersOneSharedEdge()
  {
    // Given
    OnionLayer core = Layer(RegionShape.Circle, new Size(200, 200));
    OnionLayer ring = Layer(RegionShape.Circle, new Size(400, 400)) with { IsHollow = true };

    // When
    IReadOnlyList<RegionOutline> outlines = OnionLayout.SizeLayers(new[] { core, ring });

    // Then
    Point justInside = new Point(99, 0);
    Point justOutside = new Point(101, 0);
    Assert.True(outlines[0].Contains(justInside));
    Assert.False(outlines[1].Contains(justInside));
    Assert.False(outlines[0].Contains(justOutside));
    Assert.True(outlines[1].Contains(justOutside));
  }

  [Fact]
  public void SizeLayers_WhenABandIsTooThin_MovesItsOuterEdgeAndTheLayersAroundIt()
  {
    // Given
    OnionLayer core = Layer(RegionShape.Circle, new Size(300, 300));
    OnionLayer thin = Layer(RegionShape.Circle, new Size(310, 310)) with { IsHollow = true };
    OnionLayer outermost = Layer(RegionShape.Circle, new Size(320, 320)) with { IsHollow = true };

    // When
    IReadOnlyList<RegionOutline> outlines = OnionLayout.SizeLayers(new[] { core, thin, outermost });

    // Then
    Assert.Equal(300, outlines[0].Size.Width);
    Assert.True(outlines[1].HasBandOf(BandWidth));
    Assert.True(outlines[2].HasBandOf(BandWidth));
    Assert.True(outlines[2].Size.Width >= outlines[1].Size.Width + (2 * BandWidth));
  }

  [Fact]
  public void SizeLayers_WithACircleInAHexagon_GivesTheMiddleTheCirclesShape()
  {
    // Given
    OnionLayer circle = Layer(RegionShape.Circle, new Size(200, 200));
    OnionLayer hexagon = Layer(RegionShape.Hexagon, new Size(500, 500)) with { IsHollow = true };

    // When
    IReadOnlyList<RegionOutline> outlines = OnionLayout.SizeLayers(new[] { circle, hexagon });

    // Then
    Point outsideTheCircle = new Point(75, 75);
    Assert.True(outlines[1].Contains(outsideTheCircle));
    Assert.False(outlines[1].Contains(new Point(65, 65)));
  }

  [Fact]
  public void SizeLayers_AHollowRegionWithNothingInItsMiddle_KeepsTheMiddleInProportion()
  {
    // Given
    OnionLayer ring = Layer(RegionShape.Circle, new Size(1000, 1000)) with { IsHollow = true };

    // When
    IReadOnlyList<RegionOutline> outlines = OnionLayout.SizeLayers(new[] { ring });

    // Then
    double middleRadius = OnionLayout.EmptyMiddleShare * 1000 / 2;
    Assert.False(outlines[0].Contains(new Point(middleRadius - 5, 0)));
    Assert.True(outlines[0].Contains(new Point(middleRadius + 5, 0)));
  }

  [Fact]
  public void SizeLayers_WhenALayerCantSayHowMuchToGrow_FindsTheSmallestStepInAFewTries()
  {
    // Given
    int tries = 0;
    double GrowthFor(RegionOutline outline)
    {
      tries++;

      return outline.Size.Width >= 1000 ? 1 : 1.01;
    }

    OnionLayer layer = Layer(RegionShape.Circle, new Size(200, 200)) with { GrowthFor = GrowthFor };

    // When
    IReadOnlyList<RegionOutline> outlines = OnionLayout.SizeLayers(new[] { layer });

    // Then
    Assert.InRange(outlines[0].Size.Width, 1000, 1030);
    Assert.InRange(tries, 1, 15);
  }

  private static OnionLayer Layer(RegionShape shape, Size size)
  {
    return new OnionLayer(shape, 0, false, size, null, BandWidth, _ => 1);
  }
}
