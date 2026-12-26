using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Keeping what regions name in step with the system: placements and map levels follow a node that's
/// renamed or moved, and go when it's removed.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>
  /// The nodes and levels regions name that are here now, to give to <see cref="PruneRegionPlacements"/>
  /// once the code has been read again.
  /// </summary>
  public PlacesInUse PlacesRegionsUse()
  {
    HashSet<PlacedNode> nodes = regions.SelectMany(region => region.Nodes).Where(IsHere).ToHashSet();
    HashSet<MapLevelKey> levels = regions.SelectMany(LevelsNamedBy).Where(IsHere).ToHashSet();
    return new PlacesInUse(nodes, levels);
  }

  /// <summary>
  /// Drops from each region the placements and levels that were here before and are gone now, and the
  /// placements of nodes that are now inside another placed node. What was never here stays: it may be on
  /// another machine only.
  /// </summary>
  /// <param name="before">What regions named that was here before the code was read again.</param>
  public void PruneRegionPlacements(PlacesInUse before)
  {
    DropFromRegions(
      node => before.Nodes.Contains(node) && !IsHere(node),
      level => before.Levels.Contains(level) && !IsHere(level));

    HashSet<PlacedNode> insideAnother = regions
      .SelectMany(region => region.Nodes)
      .Where(node => HoldersOf(node).Any(holder => RegionHolding(holder) is not null))
      .ToHashSet();
    DropFromRegions(insideAnother.Contains, level => false);
  }

  // Placements and levels follow an item that gets a new name or a new parent.
  private void RePointRegions(Func<RegionItem, RegionItem> newItemOf)
  {
    PlacedNode NewNodeOf(PlacedNode node) => node.Owner is null ? node : PlacedNodeOf(newItemOf(new RegionItem(node.Owner, node.Key)));

    for (int index = 0; index < regions.Count; index++)
    {
      Region region = WithLevels(regions[index], level => MovedLevel(level, newItemOf));
      List<PlacedNode> nodes = region.Nodes.Select(NewNodeOf).ToList();
      regions[index] = nodes.SequenceEqual(region.Nodes) ? region : region with { Nodes = nodes };
    }
  }

  private void RePointRegionsTo(CodeOwner before, CodeOwner after)
  {
    RePointRegions(item => item.Owner == before ? item with { Owner = after } : item);
  }

  private static MapLevelKey MovedLevel(MapLevelKey level, Func<RegionItem, RegionItem> newItemOf)
  {
    if (level.ComponentId is not null)
    {
      RegionItem component = new RegionItem(CodeOwner.ForComponent(level.ComponentId), null);
      return MapLevelKey.ForComponent(newItemOf(component).Owner.ComponentId!);
    }

    if (level.Owner is null)
    {
      return level;
    }

    RegionItem moved = newItemOf(new RegionItem(level.Owner, level.Key));
    return MapLevelKey.ForBox(moved.Owner, moved.Key);
  }

  // A removed item's own placement goes, with those of what's inside it, and so do its levels.
  private void DropFromRegions(Func<CodeOwner, bool> isGone)
  {
    DropFromRegions(
      node => node.Owner is not null && isGone(node.Owner),
      level => OwnerOf(level) is CodeOwner owner && isGone(owner));
  }

  // A region last changed on a level that's gone is drawn on the system's level, so it can still be found.
  private void DropFromRegions(Func<PlacedNode, bool> isNodeGone, Func<MapLevelKey, bool> isLevelGone)
  {
    for (int index = 0; index < regions.Count; index++)
    {
      Region region = regions[index];
      Region homed = isLevelGone(region.Home) ? region with { Home = MapLevelKey.ForSystem() } : region;
      List<PlacedNode> nodes = region.Nodes.Where(node => !isNodeGone(node)).ToList();
      List<RegionArrangement> arrangements = region.Arrangements.Where(arrangement => !isLevelGone(arrangement.Level)).ToList();
      Region emptied = nodes.Count == region.Nodes.Count ? homed : homed with { Nodes = nodes };
      regions[index] = arrangements.Count == region.Arrangements.Count ? emptied : emptied with { Arrangements = arrangements };
    }
  }

  private static CodeOwner? OwnerOf(MapLevelKey level)
  {
    return level.ComponentId is null ? level.Owner : CodeOwner.ForComponent(level.ComponentId);
  }

  private static IEnumerable<MapLevelKey> LevelsNamedBy(Region region)
  {
    return region.Arrangements.Select(arrangement => arrangement.Level).Append(region.Home);
  }

  private bool IsHere(PlacedNode node)
  {
    return node.PackageName is null ? IsHere(node.Owner!, node.Key) : HasPackageNamed(node.PackageName);
  }

  private bool IsHere(MapLevelKey level) => OwnerOf(level) is not CodeOwner owner || IsHere(owner, level.Key);

  // Reading code only ever takes away code items, packages and the package groups it empties.
  private bool IsHere(CodeOwner owner, CodeKey? key)
  {
    if (key is not null)
    {
      return CodeNodeOf(owner, key) is not null;
    }

    if (owner.IsPackageGroup)
    {
      return packageGroups.Any(group => group.Id == owner.PackageGroupId);
    }

    return owner.PackageKey is null || externalPackages.Any(package => package.Key == owner.PackageKey);
  }
}
