using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class RegionSurroundingTests
{
  private static readonly ItemId OuterId = ItemId.Parse("outer");
  private static readonly ItemId InnerId = ItemId.Parse("inner");
  private static readonly ItemId OtherId = ItemId.Parse("other");

  [Fact]
  public void WhyRefused_ForASolidOuterOrATakenMiddle_GivesAReason()
  {
    // Given
    Region solid = NewRegion(OuterId);
    Region hollow = solid with { IsHollow = true };
    Region taken = hollow with { MiddleRegionId = OtherId };
    Region inner = NewRegion(InnerId);
    Region other = NewRegion(OtherId);

    // When
    string? forSolid = Surrounding(solid, inner, other).WhyRefused(InnerId, OuterId);
    string? forTaken = Surrounding(taken, inner, other).WhyRefused(InnerId, OuterId);
    string? forEmpty = Surrounding(hollow, inner, other).WhyRefused(InnerId, OuterId);
    string? forItsOwn = Surrounding(taken, inner, other).WhyRefused(OtherId, OuterId);

    // Then
    Assert.Contains("outer", forSolid);
    Assert.Contains("other", forTaken);
    Assert.Null(forEmpty);
    Assert.Null(forItsOwn);
  }

  [Fact]
  public void WhyRefused_ForACircleOrANestedPair_GivesAReason()
  {
    // Given
    Region outer = NewRegion(OuterId) with { IsHollow = true };
    Region inner = NewRegion(InnerId) with { IsHollow = true };
    RegionSurrounding nested = Surrounding(outer, inner with { ParentId = OuterId });
    RegionSurrounding holding = Surrounding(outer with { ParentId = InnerId }, inner);
    RegionSurrounding circle = Surrounding(outer, inner with { MiddleRegionId = OuterId });

    // When / Then
    Assert.NotNull(nested.WhyRefused(InnerId, OuterId));
    Assert.NotNull(holding.WhyRefused(InnerId, OuterId));
    Assert.NotNull(circle.WhyRefused(InnerId, OuterId));
    Assert.NotNull(circle.WhyRefused(OuterId, OuterId));
  }

  private static RegionSurrounding Surrounding(params Region[] regions) => new RegionSurrounding(regions);

  private static Region NewRegion(ItemId id)
  {
    return new Region(id, id.Value, RegionColor.Parse("#F8BBD0"), MapLevelKey.ForSystem()) { Shape = RegionShape.Circle };
  }
}
