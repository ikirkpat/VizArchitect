using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// How a region is divided into its sub-regions.
/// </summary>
public sealed class RegionDivision
{
  private const string NotDividedReason = "This region has no sub-regions to share it between.";
  private const string NotASubRegionFormat = "\"{0}\" isn't one of this region's sub-regions.";

  private readonly IReadOnlyList<Region> subRegions;

  /// <summary>
  /// Reads how a region is divided.
  /// </summary>
  /// <param name="regions">Every region.</param>
  /// <param name="parentId">The divided region's ID.</param>
  public RegionDivision(IReadOnlyList<Region> regions, ItemId parentId)
  {
    subRegions = regions.Where(region => region.IsSubRegion && region.ParentId == parentId).ToList();
  }

  /// <summary>
  /// The sub-regions in their order on a map level: by their saved places. One with no saved place is
  /// where it was added, so its number is its place.
  /// </summary>
  public IReadOnlyList<Region> OrderOn(MapLevelKey level)
  {
    return subRegions
      .OrderBy(region => PlaceOn(region, level))
      .ThenBy(region => region.SubRegionNumber)
      .ThenBy(region => region.Id.Value, StringComparer.Ordinal)
      .ToList();
  }

  /// <summary>
  /// The number a new sub-region gets, which puts it last on every level.
  /// </summary>
  public int NextNumber()
  {
    double last = subRegions
      .SelectMany(region => region.Arrangements.Select(arrangement => arrangement.Place ?? 0).Append(region.SubRegionNumber!.Value))
      .DefaultIfEmpty(0)
      .Max();

    return (int)Math.Floor(last) + 1;
  }

  /// <summary>
  /// The place that puts a sub-region right after another on a level, between its new neighbors.
  /// </summary>
  /// <param name="id">The ID of the sub-region that moves.</param>
  /// <param name="afterId">The ID of the one it goes after; null to go first.</param>
  /// <param name="level">The map level.</param>
  /// <exception cref="DomainRuleException">The one to go after isn't a sub-region of the same region.</exception>
  public double PlaceAfter(ItemId id, ItemId? afterId, MapLevelKey level)
  {
    List<Region> others = OrderOn(level).Where(region => region.Id != id).ToList();
    int before = afterId is null ? -1 : others.FindIndex(region => region.Id == afterId);
    if (afterId is not null && before < 0)
    {
      throw new DomainRuleException(string.Format(NotASubRegionFormat, afterId));
    }

    double? placeBefore = before < 0 ? null : PlaceOn(others[before], level);
    double? placeAfter = before + 1 < others.Count ? PlaceOn(others[before + 1], level) : null;
    if (placeBefore is null)
    {
      return (placeAfter ?? 2) - 1;
    }

    return placeAfter is null ? placeBefore.Value + 1 : (placeBefore.Value + placeAfter.Value) / 2;
  }

  /// <summary>
  /// The same share for each of these sub-regions, all of the region together.
  /// </summary>
  /// <param name="ids">Their IDs; null for all of them.</param>
  /// <exception cref="DomainRuleException">There are none, or one isn't a sub-region of this region.</exception>
  public IReadOnlyDictionary<ItemId, double> EqualShares(IReadOnlyList<ItemId>? ids)
  {
    IReadOnlyList<ItemId> sharing = ids?.Distinct().ToList() ?? subRegions.Select(region => region.Id).ToList();
    if (sharing.Count == 0)
    {
      throw new DomainRuleException(NotDividedReason);
    }

    ItemId? stranger = sharing.FirstOrDefault(id => subRegions.All(region => region.Id != id));
    if (stranger is not null)
    {
      throw new DomainRuleException(string.Format(NotASubRegionFormat, stranger));
    }

    return sharing.ToDictionary(id => id, id => 1.0 / sharing.Count);
  }

  private static double PlaceOn(Region region, MapLevelKey level)
  {
    double? saved = region.Arrangements.FirstOrDefault(arrangement => arrangement.Level == level)?.Place;
    return saved ?? region.SubRegionNumber!.Value;
  }
}
