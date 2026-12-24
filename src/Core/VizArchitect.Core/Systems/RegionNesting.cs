using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Which regions are in which: nested in one, or in the hollow middle of one that surrounds them.
/// </summary>
public sealed class RegionNesting
{
  private readonly Dictionary<ItemId, Region> regions;
  private readonly Dictionary<ItemId, ItemId> outerIds = new Dictionary<ItemId, ItemId>();

  /// <summary>
  /// Reads how these regions are nested.
  /// </summary>
  public RegionNesting(IReadOnlyList<Region> regions)
  {
    this.regions = regions.ToDictionary(region => region.Id);
    foreach (Region region in regions)
    {
      if (region.MiddleRegionId is not null)
      {
        outerIds.TryAdd(region.MiddleRegionId, region.Id);
      }
    }
  }

  /// <summary>The region right around this one, surrounding it; null for none.</summary>
  public ItemId? OuterOf(ItemId id) => outerIds.GetValueOrDefault(id);

  /// <summary>
  /// The region this one is in: the one it's nested in, or for a surrounded region, the one the
  /// outermost region around it is nested in; null for none.
  /// </summary>
  public ItemId? ParentOf(ItemId id)
  {
    ItemId outermost = id;
    while (OuterOf(outermost) is ItemId outer)
    {
      outermost = outer;
    }

    return regions[outermost].ParentId;
  }

  /// <summary>
  /// Whether a region is anywhere inside another, nested or surrounded. A region is only inside itself
  /// when they go in a circle.
  /// </summary>
  public bool IsInside(ItemId id, ItemId otherId)
  {
    HashSet<ItemId> passed = new HashSet<ItemId>();
    ItemId? holder = HolderOf(id);
    while (holder is not null && passed.Add(holder))
    {
      if (holder == otherId)
      {
        return true;
      }

      holder = HolderOf(holder);
    }

    return false;
  }

  // What a region is directly in: the one surrounding it, or else the one it's nested in.
  private ItemId? HolderOf(ItemId id) => OuterOf(id) ?? regions[id].ParentId;
}
