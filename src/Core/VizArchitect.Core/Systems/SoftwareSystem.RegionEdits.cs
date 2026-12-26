using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Changing a region's details, and removing regions.
/// </summary>
public sealed partial class SoftwareSystem
{
  private const string SubRegionHasNoShapeFormat = "\"{0}\" is a sub-region, so its shape comes from the region it divides.";
  private const string NeedsShapeFormat = "\"{0}\" needs a shape.";

  /// <summary>
  /// Changes a region's ID, name, description, shape and color. What's in it, what it's in, its
  /// connections and its arrangements follow a new ID. One made solid lets go of the region it surrounds,
  /// which takes the middle's size.
  /// </summary>
  /// <param name="currentId">The region's ID now.</param>
  /// <param name="id">Its new ID, or the same one.</param>
  /// <param name="name">Its name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="shape">Its shape; null for a sub-region, and only then.</param>
  /// <param name="isHollow">Whether it has an empty middle.</param>
  /// <param name="color">Its color.</param>
  /// <exception cref="DomainRuleException">
  /// There's no region with <paramref name="currentId"/>, the name is blank, another region has the ID or
  /// name, or the shape doesn't suit it. Nothing was changed.
  /// </exception>
  public void EditRegion(ItemId currentId, ItemId id, string name, string? description, RegionShape? shape, bool isHollow, RegionColor color)
  {
    Region current = regions[IndexOfRegion(currentId)];
    RequireRegionIsUnique(currentId, id, name);
    RequireShapeSuits(current, shape, isHollow);

    List<Region> after = regions.ToList();
    if (!isHollow)
    {
      after = MadeSolid(after, currentId);
    }

    int index = IndexIn(after, currentId);
    after[index] = after[index] with { Name = name, Description = description, Shape = shape, IsHollow = isHollow, Color = color };
    ReplaceRegions(after);
    if (id != currentId)
    {
      GiveNewId(currentId, id);
    }
  }

  /// <summary>
  /// What removing these regions removes with them. Changes nothing.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no region with one of the IDs.</exception>
  public RegionRemoval WhatRemovingRegionsRemoves(IReadOnlyList<ItemId> ids)
  {
    foreach (ItemId id in ids)
    {
      IndexOfRegion(id);
    }

    RegionNesting nesting = new RegionNesting(regions);
    List<Region> nested = regions
      .Where(region => !ids.Contains(region.Id) && ids.Any(id => nesting.IsNestedIn(region.Id, id)))
      .ToList();
    HashSet<ItemId> gone = ids.Concat(nested.Select(region => region.Id)).ToHashSet();
    List<Integration> connections = integrations.Where(link => IsRegionIn(link.Source, gone) || IsRegionIn(link.Target, gone)).ToList();
    return new RegionRemoval(nested, connections);
  }

  /// <summary>
  /// Removes a region, with the regions nested in it and all their connections. Their nodes go to the
  /// region around it, or to none. The region it surrounds stays where it is: in the middle of the one
  /// around the removed region, or else where the removed region was.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no region with that ID.</exception>
  public void RemoveRegion(ItemId id)
  {
    RegionRemoval removal = WhatRemovingRegionsRemoves(new[] { id });
    RegionNesting nesting = new RegionNesting(regions);
    Region removed = regions[IndexOfRegion(id)];
    HashSet<ItemId> gone = removal.Nested.Select(region => region.Id).Append(id).ToHashSet();
    List<PlacedNode> freed = regions.Where(region => gone.Contains(region.Id)).SelectMany(region => region.Nodes).ToList();
    ItemId? aroundId = nesting.OuterOf(id) ?? removed.ParentId;

    List<Region> after = WithMiddleHandedOn(regions, removed, nesting.OuterOf(id)).Where(region => !gone.Contains(region.Id)).ToList();
    if (aroundId is not null)
    {
      int index = IndexIn(after, aroundId);
      after[index] = after[index] with { Nodes = after[index].Nodes.Concat(freed).ToList() };
    }

    ReplaceRegions(after);
    integrations.RemoveAll(removal.Connections.Contains);
    ForgetLevelsOf(gone, removed.Home);
  }

  private static bool IsRegionIn(LinkEnd end, HashSet<ItemId> ids) => end.Kind == ItemKind.Region && ids.Contains(end.Id!);

  private static void RequireShapeSuits(Region region, RegionShape? shape, bool isHollow)
  {
    if (region.IsSubRegion && isHollow)
    {
      throw new DomainRuleException(BadSubRegionReason);
    }

    if (region.IsSubRegion && shape is not null)
    {
      throw new DomainRuleException(string.Format(SubRegionHasNoShapeFormat, region.Name));
    }

    if (!region.IsSubRegion && shape is null)
    {
      throw new DomainRuleException(string.Format(NeedsShapeFormat, region.Name));
    }
  }

  private static List<Region> MadeSolid(List<Region> from, ItemId id)
  {
    ItemId? middleId = from[IndexIn(from, id)].MiddleRegionId;
    List<Region> after = middleId is null ? from : TakenOutOfMiddle(from, middleId);
    int index = IndexIn(after, id);
    foreach (RegionArrangement arrangement in after[index].Arrangements)
    {
      after[index] = WithArrangement(after[index], arrangement with { MiddleSize = null });
    }

    return after;
  }

  private void GiveNewId(ItemId currentId, ItemId id)
  {
    CodeOwner before = CodeOwner.ForRegion(currentId);
    CodeOwner after = CodeOwner.ForRegion(id);
    MapLevelKey Moved(MapLevelKey level) => level.Owner == before ? MapLevelKey.ForBox(after, level.Key) : level;

    for (int index = 0; index < regions.Count; index++)
    {
      Region region = WithLevels(regions[index], Moved);
      regions[index] = region with
      {
        Id = region.Id == currentId ? id : region.Id,
        ParentId = region.ParentId == currentId ? id : region.ParentId,
        MiddleRegionId = region.MiddleRegionId == currentId ? id : region.MiddleRegionId,
      };
    }

    RePointGroupHomes(owner => owner == before ? after : owner, componentId => componentId);
    RePointLinks(end => Replaced(end, LinkEnd.ForRegion(currentId), LinkEnd.ForRegion(id)));
  }

  // A region is only given new lists when a level in it changed, so the others count as unchanged.
  private static Region WithLevels(Region region, Func<MapLevelKey, MapLevelKey> newLevelOf)
  {
    Region moved = region with { Home = newLevelOf(region.Home) };
    if (region.Arrangements.All(arrangement => newLevelOf(arrangement.Level) == arrangement.Level))
    {
      return moved;
    }

    List<RegionArrangement> arrangements = region.Arrangements
      .Select(arrangement => arrangement with { Level = newLevelOf(arrangement.Level) })
      .ToList();
    return moved with { Arrangements = arrangements };
  }

  // The region a removed one surrounds goes in the middle of the one around it, at its own size. With
  // none around it, it stays at the same center.
  private static List<Region> WithMiddleHandedOn(IReadOnlyList<Region> from, Region removed, ItemId? outerId)
  {
    List<Region> after = from.ToList();
    if (outerId is not null)
    {
      int outerIndex = IndexIn(after, outerId);
      after[outerIndex] = after[outerIndex] with { MiddleRegionId = removed.MiddleRegionId };
    }

    if (removed.MiddleRegionId is not ItemId innerId)
    {
      return after;
    }

    int innerIndex = IndexIn(after, innerId);
    Region inner = after[innerIndex];
    IEnumerable<MapLevelKey> levels = removed.Arrangements.Concat(inner.Arrangements).Select(arrangement => arrangement.Level).Distinct();
    foreach (MapLevelKey level in levels.ToList())
    {
      RegionArrangement old = ArrangementOn(removed, level);
      RegionArrangement kept = ArrangementOn(inner, level) with { Rotation = Turned(old.Rotation, ArrangementOn(inner, level).Rotation) };
      inner = WithArrangement(inner, outerId is null ? kept with { Center = old.Center, Size = old.MiddleSize } : kept);
    }

    after[innerIndex] = outerId is null ? inner with { ParentId = removed.ParentId } : inner;
    if (outerId is not null)
    {
      int outerIndex = IndexIn(after, outerId);
      after[outerIndex] = WithMiddleSizesOf(after[outerIndex], removed);
    }

    return after;
  }

  private static Region WithMiddleSizesOf(Region outer, Region removed)
  {
    Region after = outer;
    IEnumerable<MapLevelKey> levels = outer.Arrangements.Concat(removed.Arrangements).Select(arrangement => arrangement.Level).Distinct();
    foreach (MapLevelKey level in levels.ToList())
    {
      after = WithArrangement(after, ArrangementOn(after, level) with { MiddleSize = ArrangementOn(removed, level).MiddleSize });
    }

    return after;
  }

  // A layer's rotation is measured from the one around it, so the two add up.
  private static double? Turned(double? outerRotation, double? innerRotation)
  {
    return WithinAFullTurn((outerRotation ?? 0) + (innerRotation ?? 0));
  }

  // The levels inside removed regions are gone. What was last changed there is drawn where the removed
  // region was, so it can still be found.
  private void ForgetLevelsOf(HashSet<ItemId> gone, MapLevelKey home)
  {
    bool IsGone(MapLevelKey level) => level.Owner?.RegionId is ItemId regionId && gone.Contains(regionId);
    MapLevelKey newHome = IsGone(home) ? MapLevelKey.ForSystem() : home;

    for (int index = 0; index < regions.Count; index++)
    {
      Region region = regions[index];
      Region moved = IsGone(region.Home) ? region with { Home = newHome } : region;
      bool hasGoneLevel = region.Arrangements.Any(arrangement => IsGone(arrangement.Level));
      regions[index] = hasGoneLevel ? moved with { Arrangements = region.Arrangements.Where(arrangement => !IsGone(arrangement.Level)).ToList() } : moved;
    }

    for (int index = 0; index < packageGroups.Count; index++)
    {
      PackageGroup group = packageGroups[index];
      if (group.Home is MapLevelKey groupHome && IsGone(groupHome))
      {
        packageGroups[index] = new PackageGroup(group.Id, group.Name, group.Description, group.PackageNames, newHome);
      }
    }
  }
}
