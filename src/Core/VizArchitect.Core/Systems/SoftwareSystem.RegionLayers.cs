using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Putting a region in another's hollow middle, and taking it out. The two share an edge, so its size
/// is only saved on the outer one.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>
  /// What <see cref="SurroundRegion"/> would drop. Changes nothing.
  /// </summary>
  /// <exception cref="DomainRuleException">It's refused, as <see cref="SurroundRegion"/> would refuse it.</exception>
  public RegionMoveDrops WhatSurroundingDrops(ItemId id, ItemId? outerId) => WorkOutSurrounding(id, outerId).Drops;

  /// <summary>
  /// Puts a region in another's hollow middle, or takes it out of the one it's in. What it surrounds
  /// goes along. Going in, it leaves the region it was in, and the middle takes its size. Coming out,
  /// it takes the middle's size on every level, and is in the same region as the one that was around
  /// it. Connections that end up between a region and one nested in it are removed.
  /// </summary>
  /// <param name="id">The region's ID.</param>
  /// <param name="outerId">The ID of the region to put around it; null to take it out.</param>
  /// <param name="level">The map level it's done on.</param>
  /// <param name="places">How to arrange regions afterwards; none leaves them as they are.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such region, or <see cref="RegionSurrounding.WhyRefused"/> gives a reason. Nothing was changed.
  /// </exception>
  public void SurroundRegion(ItemId id, ItemId? outerId, MapLevelKey level, IReadOnlyList<RegionPlace> places)
  {
    WorkedOutMove worked = WorkOutSurrounding(id, outerId);
    List<Region> touched = worked.Regions
      .Select(region => regions.Contains(region) ? region : region with { Home = level })
      .ToList();
    List<Region> after = Arranged(touched, places);
    ReplaceRegions(after);
    integrations.RemoveAll(worked.Drops.Connections.Contains);
  }

  private WorkedOutMove WorkOutSurrounding(ItemId id, ItemId? outerId)
  {
    IndexOfRegion(id);
    List<Region> after = regions.ToList();
    RegionSurrounding surrounding = new RegionSurrounding(regions);
    if (surrounding.OuterOf(id) == outerId)
    {
      return new WorkedOutMove(after, new RegionMoveDrops(Array.Empty<DroppedPlacement>(), Array.Empty<Integration>()));
    }

    if (outerId is not null)
    {
      IndexOfRegion(outerId);
      if (surrounding.WhyRefused(id, outerId) is string reason)
      {
        throw new DomainRuleException(reason);
      }
    }

    if (surrounding.OuterOf(id) is not null)
    {
      after = TakenOutOfMiddle(after, id);
    }

    if (outerId is not null)
    {
      after = PutInMiddle(after, id, outerId);
    }

    IReadOnlyList<Integration> broken = new RegionNesting(after).ConnectionsBrokenBy(integrations);
    return new WorkedOutMove(after, new RegionMoveDrops(Array.Empty<DroppedPlacement>(), broken));
  }

  // A sub-region that goes in has no shape of its own yet, so it gets one.
  private static List<Region> PutInMiddle(IReadOnlyList<Region> from, ItemId id, ItemId outerId)
  {
    List<Region> after = from.ToList();
    int index = IndexIn(after, id);
    int outerIndex = IndexIn(after, outerId);
    Region inner = after[index];
    Region outer = after[outerIndex];
    foreach (RegionArrangement arrangement in inner.Arrangements)
    {
      outer = WithMiddleSize(outer, arrangement.Level, arrangement.Size);
    }

    IReadOnlyList<RegionArrangement> arrangements = inner.Arrangements
      .Select(arrangement => new RegionArrangement(arrangement.Level) { Rotation = arrangement.Rotation, MiddleSize = arrangement.MiddleSize })
      .Where(arrangement => arrangement != new RegionArrangement(arrangement.Level))
      .ToList();
    after[outerIndex] = outer with { MiddleRegionId = id };
    after[index] = inner with
    {
      ParentId = null,
      SubRegionNumber = null,
      Shape = inner.Shape ?? RegionShape.Rectangle,
      Arrangements = arrangements,
    };
    return after;
  }

  private static List<Region> TakenOutOfMiddle(IReadOnlyList<Region> from, ItemId id)
  {
    List<Region> after = from.ToList();
    RegionNesting nesting = new RegionNesting(from);
    int index = IndexIn(after, id);
    int outerIndex = IndexIn(after, nesting.OuterOf(id)!);
    after[index] = after[index] with { ParentId = nesting.ParentOf(id), Arrangements = SizesAfterLeaving(after[outerIndex], after[index]) };
    after[outerIndex] = after[outerIndex] with { MiddleRegionId = null };
    return after;
  }

  // The size it shared with the one around it, and the size of its own middle, on each level that has
  // one. Where it was and how it was turned were measured from the one around it, so they go.
  private static IReadOnlyList<RegionArrangement> SizesAfterLeaving(Region outer, Region inner)
  {
    return outer.Arrangements.Concat(inner.Arrangements)
      .Select(arrangement => arrangement.Level)
      .Distinct()
      .Select(level => new RegionArrangement(level)
      {
        Size = ArrangementOn(outer, level).MiddleSize,
        MiddleSize = ArrangementOn(inner, level).MiddleSize,
      })
      .Where(arrangement => arrangement.Size is not null || arrangement.MiddleSize is not null)
      .ToList();
  }
}
