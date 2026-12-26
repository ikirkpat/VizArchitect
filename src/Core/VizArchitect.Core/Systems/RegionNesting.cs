using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Which regions are in which: nested in one, or in the hollow middle of one that surrounds them.
/// </summary>
public sealed class RegionNesting
{
  private readonly Dictionary<ItemId, Region> regions;
  private readonly RegionSurrounding surrounding;

  /// <summary>
  /// Reads how these regions are nested.
  /// </summary>
  public RegionNesting(IReadOnlyList<Region> regions)
  {
    this.regions = regions.ToDictionary(region => region.Id);
    surrounding = new RegionSurrounding(regions);
  }

  /// <summary>The region right around this one, surrounding it; null for none.</summary>
  public ItemId? OuterOf(ItemId id) => surrounding.OuterOf(id);

  /// <summary>
  /// The region this one is in: the one it's nested in, or for a surrounded region, the one the
  /// outermost region around it is nested in; null for none.
  /// </summary>
  public ItemId? ParentOf(ItemId id) => regions[surrounding.OutermostOf(id)].ParentId;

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

  /// <summary>
  /// Whether a region is nested in another, however deep. A region in a hollow region's middle is as
  /// nested as the one around it: beside it, not in it.
  /// </summary>
  public bool IsNestedIn(ItemId id, ItemId otherId)
  {
    HashSet<ItemId> passed = new HashSet<ItemId>();
    ItemId? parent = ParentOf(id);
    while (parent is not null && passed.Add(parent))
    {
      if (parent == otherId)
      {
        return true;
      }

      parent = ParentOf(parent);
    }

    return false;
  }

  /// <summary>
  /// The connections a move breaks: those between two of these regions, as they are after it, where
  /// one is nested in the other.
  /// </summary>
  public IReadOnlyList<Integration> ConnectionsBrokenBy(IEnumerable<Integration> links)
  {
    return links
      .Where(link => link.Source.Kind == ItemKind.Region)
      .Where(link => IsNestedIn(link.Source.Id!, link.Target.Id!) || IsNestedIn(link.Target.Id!, link.Source.Id!))
      .ToList();
  }

  // What a region is directly in: the one surrounding it, or else the one it's nested in.
  private ItemId? HolderOf(ItemId id) => OuterOf(id) ?? regions[id].ParentId;
}
