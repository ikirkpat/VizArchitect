using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Moving, resizing and turning regions on a map level by hand.
/// </summary>
public sealed partial class SoftwareSystem
{
  private const double FullTurn = 360;
  private const string BadRegionSizeReason = "A region's width and height have to be more than 0.";
  private const string BadRegionSpotReason = "A region's position and rotation have to be numbers.";
  private const string BadShareReason = "A sub-region's share has to be more than 0, and at most 1.";
  private const string OnlyShareFormat = "\"{0}\" is a sub-region, so only its share can be set. The region it divides decides the rest.";
  private const string NoShareFormat = "\"{0}\" isn't a sub-region, so it has no share.";
  private const string NoMiddleFormat = "\"{0}\" isn't hollow, so it has no middle.";

  /// <summary>
  /// Arranges regions, each on its arrangement's level; their arrangements on other levels stay.
  /// </summary>
  /// <param name="places">
  /// The arrangements, each replacing the region's saved one. A rotation is kept from 0 to 360
  /// degrees. A surrounded region's size is saved as the middle of the one around it, and stays as it
  /// is when it's left out; giving it a center takes it out of the middle. A sub-region only takes a
  /// share, and keeps its place among the others.
  /// </param>
  /// <exception cref="DomainRuleException">
  /// There's no such region, or an arrangement doesn't suit it. Nothing was changed.
  /// </exception>
  public void ArrangeRegions(IReadOnlyList<RegionPlace> places) => ReplaceRegions(Arranged(regions, places));

  /// <summary>
  /// Clears how regions are arranged on a level: where they are, how they're turned and sized, and
  /// sub-regions' places and shares. What surrounds what, and what's a sub-region, stays.
  /// </summary>
  /// <param name="level">The map level.</param>
  /// <param name="regionIds">
  /// The regions; null for all of them. One that's surrounded takes the size it shares off the region
  /// around it.
  /// </param>
  /// <exception cref="DomainRuleException">There's no such region. Nothing was changed.</exception>
  public void ResetRegions(MapLevelKey level, IReadOnlyList<ItemId>? regionIds)
  {
    HashSet<ItemId> resetIds = RegionsToReset(regionIds);
    ReplaceRegions(regions.Select(region => ResetOn(region, level, resetIds)).ToList());
  }

  /// <summary>
  /// The regions whose saved arrangement <see cref="ResetRegions"/> would change.
  /// </summary>
  /// <param name="level">The map level.</param>
  /// <param name="regionIds">The regions to reset; null for all of them.</param>
  /// <exception cref="DomainRuleException">There's no such region.</exception>
  public IReadOnlyList<Region> RegionsArrangedOn(MapLevelKey level, IReadOnlyList<ItemId>? regionIds)
  {
    HashSet<ItemId> resetIds = RegionsToReset(regionIds);
    return regions.Where(region => ArrangementOn(ResetOn(region, level, resetIds), level) != ArrangementOn(region, level)).ToList();
  }

  private HashSet<ItemId> RegionsToReset(IReadOnlyList<ItemId>? regionIds)
  {
    if (regionIds is null)
    {
      return regions.Select(region => region.Id).ToHashSet();
    }

    return regionIds.Select(id => RegionWithId(id).Id).ToHashSet();
  }

  private static Region ResetOn(Region region, MapLevelKey level, HashSet<ItemId> resetIds)
  {
    if (resetIds.Contains(region.Id))
    {
      return WithArrangement(region, new RegionArrangement(level));
    }

    if (region.MiddleRegionId is ItemId middleId && resetIds.Contains(middleId))
    {
      return WithArrangement(region, ArrangementOn(region, level) with { MiddleSize = null });
    }

    return region;
  }

  private void ReplaceRegions(IReadOnlyList<Region> after)
  {
    List<Region> replaced = after.ToList();
    regions.Clear();
    regions.AddRange(replaced);
  }

  // Outer layers first, so a middle's size given with the region in it is the one that's kept.
  private static List<Region> Arranged(IReadOnlyList<Region> from, IReadOnlyList<RegionPlace> places)
  {
    List<Region> after = from.ToList();
    RegionSurrounding surrounding = new RegionSurrounding(from);
    foreach (RegionPlace place in places)
    {
      Region region = after[IndexIn(after, place.RegionId)];
      RequireSuits(region, place.Arrangement);
    }

    foreach (RegionPlace place in places.OrderBy(place => surrounding.LayersOf(place.RegionId).ToList().IndexOf(place.RegionId)))
    {
      after = ArrangedOne(after, place);
    }

    return after;
  }

  private static List<Region> ArrangedOne(List<Region> from, RegionPlace place)
  {
    RegionArrangement arrangement = place.Arrangement with { Rotation = WithinAFullTurn(place.Arrangement.Rotation) };
    List<Region> after = from;
    if (arrangement.Center is not null && new RegionSurrounding(from).OuterOf(place.RegionId) is not null)
    {
      after = TakenOutOfMiddle(from, place.RegionId);
    }

    int index = IndexIn(after, place.RegionId);
    Region region = after[index];
    if (region.IsSubRegion)
    {
      after[index] = WithArrangement(region, ArrangementOn(region, arrangement.Level) with { Share = arrangement.Share });
      return after;
    }

    if (new RegionSurrounding(after).OuterOf(place.RegionId) is ItemId outerId)
    {
      int outerIndex = IndexIn(after, outerId);
      after[outerIndex] = WithMiddleSize(after[outerIndex], arrangement.Level, arrangement.Size);
      arrangement = arrangement with { Size = null };
    }

    after[index] = WithArrangement(region, arrangement);
    return after;
  }

  private static Region WithMiddleSize(Region outer, MapLevelKey level, RegionSize? size)
  {
    return size is null ? outer : WithArrangement(outer, ArrangementOn(outer, level) with { MiddleSize = size });
  }

  private static RegionArrangement ArrangementOn(Region region, MapLevelKey level)
  {
    return region.Arrangements.FirstOrDefault(arrangement => arrangement.Level == level) ?? new RegionArrangement(level);
  }

  // One that leaves everything automatic isn't kept.
  private static Region WithArrangement(Region region, RegionArrangement arrangement)
  {
    IEnumerable<RegionArrangement> onOtherLevels = region.Arrangements.Where(saved => saved.Level != arrangement.Level);
    bool isAutomatic = arrangement == new RegionArrangement(arrangement.Level);
    return region with { Arrangements = isAutomatic ? onOtherLevels.ToList() : onOtherLevels.Append(arrangement).ToList() };
  }

  private static void RequireSuits(Region region, RegionArrangement arrangement)
  {
    RequireIsSize(arrangement.Size);
    RequireIsSize(arrangement.MiddleSize);
    bool hasBadSpot = arrangement.Center is RegionSpot center && !(double.IsFinite(center.X) && double.IsFinite(center.Y));
    bool hasBadTurn = arrangement.Rotation is double rotation && !double.IsFinite(rotation);
    if (hasBadSpot || hasBadTurn)
    {
      throw new DomainRuleException(BadRegionSpotReason);
    }

    if (region.IsSubRegion)
    {
      RequireSuitsSubRegion(region, arrangement);
      return;
    }

    if (arrangement.Share is not null)
    {
      throw new DomainRuleException(string.Format(NoShareFormat, region.Name));
    }

    if (arrangement.MiddleSize is not null && !region.IsHollow)
    {
      throw new DomainRuleException(string.Format(NoMiddleFormat, region.Name));
    }
  }

  private static void RequireSuitsSubRegion(Region region, RegionArrangement arrangement)
  {
    bool hasMore = arrangement.Center is not null || arrangement.Rotation is not null || arrangement.Size is not null || arrangement.MiddleSize is not null;
    if (hasMore)
    {
      throw new DomainRuleException(string.Format(OnlyShareFormat, region.Name));
    }

    if (arrangement.Share is double share && !(share > 0 && share <= 1))
    {
      throw new DomainRuleException(BadShareReason);
    }
  }

  private static void RequireIsSize(RegionSize? size)
  {
    if (size is not RegionSize given)
    {
      return;
    }

    bool isSize = given.Width > 0 && given.Height > 0 && double.IsFinite(given.Width) && double.IsFinite(given.Height);
    if (!isSize)
    {
      throw new DomainRuleException(BadRegionSizeReason);
    }
  }

  // From 0 up to 360 degrees. Not turned at all is the same as automatic.
  private static double? WithinAFullTurn(double? rotation)
  {
    if (rotation is null)
    {
      return null;
    }

    double turned = ((rotation.Value % FullTurn) + FullTurn) % FullTurn;
    return turned == 0 ? null : turned;
  }
}
