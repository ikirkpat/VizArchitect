using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class RegionDivisionTests
{
  private static readonly ItemId ParentId = ItemId.Parse("parent");
  private static readonly MapLevelKey SystemLevel = MapLevelKey.ForSystem();

  [Fact]
  public void OrderOn_SortsByPlaceThenNumberThenId()
  {
    // Given
    Region[] regions = { Part("c", 3), Part("b", 2), Part("also-b", 2), Part("a", 1), PartAt("early", 9, 1.5) };

    // When
    IReadOnlyList<Region> onSystem = new RegionDivision(regions, ParentId).OrderOn(SystemLevel);
    IReadOnlyList<Region> onWorld = new RegionDivision(regions, ParentId).OrderOn(MapLevelKey.ForWorld());

    // Then
    Assert.Equal(new[] { "a", "early", "also-b", "b", "c" }, onSystem.Select(region => region.Id.Value));
    Assert.Equal(new[] { "a", "also-b", "b", "c", "early" }, onWorld.Select(region => region.Id.Value));
  }

  [Fact]
  public void PlaceAfter_IsBetweenTheTwoNeighbors()
  {
    // Given
    RegionDivision division = new RegionDivision(new[] { Part("a", 1), Part("b", 2), Part("c", 3) }, ParentId);
    ItemId c = ItemId.Parse("c");

    // When
    double first = division.PlaceAfter(c, null, SystemLevel);
    double between = division.PlaceAfter(c, ItemId.Parse("a"), SystemLevel);
    double last = division.PlaceAfter(ItemId.Parse("a"), c, SystemLevel);

    // Then
    Assert.True(first < 1);
    Assert.InRange(between, 1.001, 1.999);
    Assert.True(last > 3);
  }

  [Fact]
  public void EqualShares_AddUpToOne()
  {
    // Given
    RegionDivision division = new RegionDivision(new[] { Part("a", 1), Part("b", 2), Part("c", 3) }, ParentId);

    // When
    IReadOnlyDictionary<ItemId, double> shares = division.EqualShares(null);

    // Then
    Assert.Equal(3, shares.Count);
    Assert.Equal(1, shares.Values.Sum(), 9);
    Assert.Single(shares.Values.Distinct());
  }

  private static Region Part(string id, int number)
  {
    return new Region(ItemId.Parse(id), id, RegionColor.Parse("#F8BBD0"), SystemLevel) { ParentId = ParentId, SubRegionNumber = number };
  }

  private static Region PartAt(string id, int number, double place)
  {
    return Part(id, number) with { Arrangements = new[] { new RegionArrangement(SystemLevel) { Place = place } } };
  }
}
