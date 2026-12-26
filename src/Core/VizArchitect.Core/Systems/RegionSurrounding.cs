using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Which regions surround which. A region in the hollow middle of another, and so on inwards, makes
/// an onion: its layers are the regions, outermost first.
/// </summary>
public sealed class RegionSurrounding
{
  private const string SurroundsItselfFormat = "\"{0}\" can't surround itself.";
  private const string NotHollowFormat = "\"{0}\" isn't hollow, so it can't surround a region.";
  private const string MiddleTakenFormat = "\"{0}\" already surrounds \"{1}\".";
  private const string InCircleFormat = "\"{0}\" can't surround \"{1}\", which is around it.";
  private const string NestedFormat = "\"{0}\" is nested in \"{1}\". Take it out first.";

  private readonly IReadOnlyList<Region> regions;
  private readonly Dictionary<ItemId, ItemId> outerIds = new Dictionary<ItemId, ItemId>();
  private readonly Dictionary<ItemId, ItemId> middleIds = new Dictionary<ItemId, ItemId>();

  /// <summary>
  /// Reads how these regions surround each other.
  /// </summary>
  public RegionSurrounding(IReadOnlyList<Region> regions)
  {
    this.regions = regions;
    foreach (Region region in regions)
    {
      if (region.MiddleRegionId is not null)
      {
        outerIds.TryAdd(region.MiddleRegionId, region.Id);
        middleIds[region.Id] = region.MiddleRegionId;
      }
    }
  }

  /// <summary>The region right around this one, surrounding it; null for none.</summary>
  public ItemId? OuterOf(ItemId id) => outerIds.GetValueOrDefault(id);

  /// <summary>
  /// Why a region can't go in another's hollow middle, or null when it can, or is there already.
  /// </summary>
  /// <param name="innerId">The ID of the region to surround.</param>
  /// <param name="outerId">The ID of the region to put around it.</param>
  public string? WhyRefused(ItemId innerId, ItemId outerId)
  {
    Region inner = regions.Single(region => region.Id == innerId);
    Region outer = regions.Single(region => region.Id == outerId);
    if (innerId == outerId)
    {
      return string.Format(SurroundsItselfFormat, outer.Name);
    }

    if (!outer.IsHollow)
    {
      return string.Format(NotHollowFormat, outer.Name);
    }

    if (outer.MiddleRegionId is ItemId middleId && middleId != innerId)
    {
      string middleName = regions.FirstOrDefault(region => region.Id == middleId)?.Name ?? middleId.Value;
      return string.Format(MiddleTakenFormat, outer.Name, middleName);
    }

    RegionNesting nesting = new RegionNesting(regions);
    if (nesting.IsNestedIn(innerId, outerId))
    {
      return string.Format(NestedFormat, inner.Name, outer.Name);
    }

    return nesting.IsInside(outerId, innerId) ? string.Format(InCircleFormat, outer.Name, inner.Name) : null;
  }

  /// <summary>
  /// Every layer of the onion a region is in, outermost first: only itself when it neither surrounds
  /// a region nor is surrounded.
  /// </summary>
  public IReadOnlyList<ItemId> LayersOf(ItemId id)
  {
    List<ItemId> layers = new List<ItemId>();
    ItemId? layer = OutermostOf(id);
    while (layer is not null)
    {
      layers.Add(layer);
      layer = middleIds.GetValueOrDefault(layer);
    }

    return layers;
  }

  /// <summary>The outermost layer of the onion a region is in: itself when nothing surrounds it.</summary>
  public ItemId OutermostOf(ItemId id)
  {
    ItemId outermost = id;
    while (OuterOf(outermost) is ItemId outer)
    {
      outermost = outer;
    }

    return outermost;
  }
}
