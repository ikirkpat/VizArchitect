using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class RegionOutlineTests
{
  private static readonly Point Center = new Point(300, 200);
  private static readonly Size Size = new Size(200, 100);

  [Theory]
  [InlineData(RegionShape.Rectangle, 95, 45, true)]
  [InlineData(RegionShape.Oval, 95, 45, false)]
  [InlineData(RegionShape.Oval, 0, 48, true)]
  [InlineData(RegionShape.Triangle, 95, -45, false)]
  [InlineData(RegionShape.Triangle, 90, 48, true)]
  [InlineData(RegionShape.Hexagon, 95, -45, false)]
  [InlineData(RegionShape.Hexagon, 95, 0, true)]
  [InlineData(RegionShape.Octagon, 95, 45, false)]
  [InlineData(RegionShape.Octagon, 95, 15, true)]
  public void Contains_ForEachShape_IsTrueInsideAndFalseInTheCornersItLeavesOut(RegionShape shape, double right, double down, bool isInside)
  {
    // Given
    RegionOutline outline = RegionOutline.ForShape(shape, Size, Center, 0);
    Point spot = Center + new Vector(right, down);

    // When
    bool contains = outline.Contains(spot);

    // Then
    Assert.Equal(isInside, contains);
  }

  [Fact]
  public void Contains_InAHollowRegionsMiddle_IsFalse()
  {
    // Given
    RegionOutline middle = RegionOutline.ForShape(RegionShape.Circle, new Size(60, 60), Center, 0);
    RegionOutline band = RegionOutline.ForShape(RegionShape.Rectangle, Size, Center, 0).WithMiddle(middle);

    // When
    bool containsMiddle = band.Contains(Center + new Vector(20, 0));
    bool containsBand = band.Contains(Center + new Vector(40, 0));

    // Then
    Assert.False(containsMiddle);
    Assert.True(containsBand);
  }

  [Theory]
  [InlineData(RegionShape.Rectangle)]
  [InlineData(RegionShape.Circle)]
  [InlineData(RegionShape.Oval)]
  [InlineData(RegionShape.Triangle)]
  [InlineData(RegionShape.Hexagon)]
  [InlineData(RegionShape.Octagon)]
  public void SmallestAround_ForEachShape_HoldsAllItsContents(RegionShape shape)
  {
    // Given
    IReadOnlyList<LayoutCircle> contents = new[]
    {
      new LayoutCircle(new Point(-120, -40), 30),
      new LayoutCircle(new Point(80, -40), 50),
      new LayoutCircle(new Point(0, 60), 20),
    };

    // When
    Size size = RegionOutline.SmallestAround(shape, contents);

    // Then
    RegionOutline outline = RegionOutline.ForShape(shape, size, new Point(0, 0), 0);
    Assert.All(contents, circle => Assert.True(outline.Holds(circle)));
    RegionOutline smaller = RegionOutline.ForShape(shape, size * 0.98, new Point(0, 0), 0);
    Assert.Contains(contents, circle => !smaller.Holds(circle));
  }

  [Theory]
  [InlineData(0)]
  [InlineData(30)]
  public void EdgeToward_ASpotOutside_IsOnTheOutline(double rotation)
  {
    // Given
    RegionOutline outline = RegionOutline.ForShape(RegionShape.Hexagon, Size, Center, rotation);
    Point outside = new Point(900, 350);

    // When
    Point edge = outline.EdgeToward(outside);

    // Then
    Vector outward = (outside - Center) / ((Vector)(outside - Center)).Length;
    Assert.True(outline.Contains(edge - outward));
    Assert.False(outline.Contains(edge + outward));
  }

  [Fact]
  public void Circle_WithDifferentWidthAndHeight_UsesTheLarger()
  {
    // When
    RegionOutline circle = RegionOutline.ForShape(RegionShape.Circle, Size, Center, 0);

    // Then
    Assert.Equal(new Size(200, 200), circle.Size);
    Assert.True(circle.Contains(Center + new Vector(0, 95)));
  }
}
