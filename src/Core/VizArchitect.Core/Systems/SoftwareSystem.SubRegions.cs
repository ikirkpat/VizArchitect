using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Dividing a region into sub-regions, each fitted to a part of it.
/// </summary>
public sealed partial class SoftwareSystem
{
  private const string NothingToDivideFormat = "\"{0}\" isn't in a region, so it can't be a sub-region.";
  private const string AlreadySubRegionFormat = "\"{0}\" is already a sub-region.";
  private const string NotSubRegionFormat = "\"{0}\" isn't a sub-region.";

  /// <summary>
  /// Adds a sub-region, after the others of the region it divides. It gets its shape from that region,
  /// so any it was given is dropped.
  /// </summary>
  /// <param name="region">The sub-region, with nothing in it and the ID of the region it divides as its parent.</param>
  /// <exception cref="DomainRuleException">
  /// The name is blank, another region has the ID or name, or there's no region to divide.
  /// </exception>
  public void AddSubRegion(Region region)
  {
    if (region.ParentId is null)
    {
      throw new DomainRuleException(string.Format(NothingToDivideFormat, region.Name));
    }

    AddRegion(region with
    {
      Shape = null,
      IsHollow = false,
      SubRegionNumber = new RegionDivision(regions, region.ParentId).NextNumber(),
    });
  }

  /// <summary>
  /// Fits a nested region to the one it's in, as its last sub-region. It gives up its shape, middle and
  /// arrangements. A region it surrounded is left beside it, and it leaves the middle it was in.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such region, it isn't in one, or it's a sub-region already. Nothing was changed.
  /// </exception>
  public void MakeSubRegion(ItemId id)
  {
    Region region = regions[IndexOfRegion(id)];
    if (region.IsSubRegion)
    {
      throw new DomainRuleException(string.Format(AlreadySubRegionFormat, region.Name));
    }

    if (new RegionNesting(regions).ParentOf(id) is not ItemId parentId)
    {
      throw new DomainRuleException(string.Format(NothingToDivideFormat, region.Name));
    }

    List<Region> after = regions.ToList();
    if (region.MiddleRegionId is not null)
    {
      after = TakenOutOfMiddle(after, region.MiddleRegionId);
    }

    if (new RegionSurrounding(after).OuterOf(id) is not null)
    {
      after = TakenOutOfMiddle(after, id);
    }

    int index = IndexIn(after, id);
    after[index] = after[index] with
    {
      Shape = null,
      IsHollow = false,
      SubRegionNumber = new RegionDivision(after, parentId).NextNumber(),
      Arrangements = Array.Empty<RegionArrangement>(),
    };
    ReplaceRegions(after);
  }

  /// <summary>
  /// Moves a sub-region to a new place among the others on one level. Only that one changes.
  /// </summary>
  /// <param name="id">The sub-region's ID.</param>
  /// <param name="afterId">The ID of the one it goes after; null to go first.</param>
  /// <param name="level">The map level.</param>
  /// <exception cref="DomainRuleException">
  /// It isn't a sub-region, or the other isn't one of the same region. Nothing was changed.
  /// </exception>
  public void MoveSubRegion(ItemId id, ItemId? afterId, MapLevelKey level)
  {
    int index = IndexOfRegion(id);
    Region region = regions[index];
    if (!region.IsSubRegion)
    {
      throw new DomainRuleException(string.Format(NotSubRegionFormat, region.Name));
    }

    double place = new RegionDivision(regions, region.ParentId!).PlaceAfter(id, afterId, level);
    regions[index] = WithArrangement(region, ArrangementOn(region, level) with { Place = place });
  }

  /// <summary>
  /// Gives sub-regions of a region the same share of it on one level. The others keep theirs.
  /// </summary>
  /// <param name="id">The ID of the region they divide.</param>
  /// <param name="subRegionIds">Their IDs; null for all of them.</param>
  /// <param name="level">The map level.</param>
  /// <exception cref="DomainRuleException">
  /// The region isn't divided, or one isn't a sub-region of it. Nothing was changed.
  /// </exception>
  public void ShareEqually(ItemId id, IReadOnlyList<ItemId>? subRegionIds, MapLevelKey level)
  {
    IndexOfRegion(id);
    IReadOnlyDictionary<ItemId, double> shares = new RegionDivision(regions, id).EqualShares(subRegionIds);
    List<RegionPlace> places = shares
      .Select(share => new RegionPlace(share.Key, new RegionArrangement(level) { Share = share.Value }))
      .ToList();
    ArrangeRegions(places);
  }
}
