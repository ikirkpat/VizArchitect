using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Putting nodes and regions in regions, and taking them out. What a move drops is worked out in one
/// place, so checking a move and making it can't disagree.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>Why the open system can't be put in a region.</summary>
  public const string OpenSystemInRegionReason = "The open system can't be placed in a region.";

  private const string RegionInOneInsideItFormat = "\"{0}\" can't go in \"{1}\", which is inside it.";
  private const string InsidePlacedNodeFormat = "\"{0}\" is inside \"{1}\", which is in the region \"{2}\". Take \"{1}\" out of the region first.";

  /// <summary>
  /// What a move would drop. Changes nothing.
  /// </summary>
  /// <exception cref="DomainRuleException">The move is refused, as <see cref="MoveToRegion"/> would refuse it.</exception>
  public RegionMoveDrops WhatMoveDrops(RegionMove move) => WorkOut(move, null).Drops;

  /// <summary>
  /// Puts items in a region, or takes them out of theirs. A node leaves the region it was in, and
  /// what's inside it leaves its own. A region leaves the one it was nested in or surrounded by,
  /// taking what's in it and what it surrounds along; its saved arrangements go, since they're
  /// measured from the region around it. Connections the move breaks are removed.
  /// </summary>
  /// <param name="move">The items, and where they go.</param>
  /// <param name="level">The map level it's made on.</param>
  /// <param name="places">How to arrange regions there; none leaves them to the map's layout.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such item or region, an item is the open system, a node is inside one that's placed, or
  /// a region would be inside itself, or an arrangement doesn't suit its region. Nothing was changed.
  /// </exception>
  public void MoveToRegion(RegionMove move, MapLevelKey level, IReadOnlyList<RegionPlace> places)
  {
    WorkedOutMove worked = WorkOut(move, level);
    List<Region> after = Arranged(worked.Regions, places);
    ReplaceRegions(after);
    integrations.RemoveAll(worked.Drops.Connections.Contains);
  }

  /// <summary>
  /// The nodes that leave their regions when items move into a parent, such as build units into a
  /// component or packages into a group: each placed one, when the parent is in a region itself or
  /// inside something that is. Changes nothing.
  /// </summary>
  /// <param name="items">The items that move.</param>
  /// <param name="toParent">What they move into.</param>
  public IReadOnlyList<DroppedPlacement> PlacementsDroppedByMove(IReadOnlyList<RegionItem> items, RegionItem toParent)
  {
    PlacedNode parent = PlacedNodeOf(toParent);
    bool isParentPlaced = HoldersOf(parent).Prepend(parent).Any(holder => RegionHolding(holder) is not null);
    if (!isParentPlaced)
    {
      return Array.Empty<DroppedPlacement>();
    }

    HashSet<PlacedNode> moving = items.Select(PlacedNodeOf).ToHashSet();
    return PlacementsWhere(node => moving.Contains(node) || HoldersOf(node).Any(moving.Contains));
  }

  /// <summary>
  /// The node a box on the map stands for. A package that isn't here is named by its key.
  /// </summary>
  /// <exception cref="DomainRuleException">It's the open system, which can't be placed.</exception>
  public PlacedNode PlacedNodeOf(RegionItem item)
  {
    CodeOwner owner = item.Owner;
    if (owner.IsSystem)
    {
      throw new DomainRuleException(OpenSystemInRegionReason);
    }

    if (item.Key is not null)
    {
      return PlacedNode.ForCode(owner, item.Key);
    }

    if (owner.PackageKey is string packageKey)
    {
      string name = externalPackages.FirstOrDefault(package => package.Key == packageKey)?.Name ?? packageKey;
      return PlacedNode.ForPackage(name);
    }

    if (owner.IsBuildUnit)
    {
      return PlacedNode.ForBuildUnit(owner.ComponentId!, owner.BuildUnitId!);
    }

    if (owner.IsComponent)
    {
      return PlacedNode.ForComponent(owner.ComponentId!);
    }

    return owner.IsPackageGroup ? PlacedNode.ForPackageGroup(owner.PackageGroupId!) : PlacedNode.ForExternalSystem(owner.ExternalSystemId!);
  }

  // The regions as a move leaves them, and what it drops. With no level, no region's home changes.
  private WorkedOutMove WorkOut(RegionMove move, MapLevelKey? level)
  {
    RegionNesting nesting = new RegionNesting(regions);
    HashSet<ItemId> movedRegions = RegionsMovedBy(move, nesting);
    HashSet<PlacedNode> movedNodes = NodesMovedBy(move, movedRegions, nesting);
    IReadOnlyList<DroppedPlacement> dropped = move.ToRegionId is null
      ? Array.Empty<DroppedPlacement>()
      : PlacementsWhere(node => HoldersOf(node).Any(movedNodes.Contains));

    HashSet<PlacedNode> leaving = dropped.Select(placement => placement.Node).Concat(movedNodes).ToHashSet();
    List<Region> after = new List<Region>();
    foreach (Region region in regions)
    {
      Region nested = movedRegions.Contains(region.Id) ? MovedInto(region, move.ToRegionId, nesting) : region;
      Region emptied = WithoutMiddleIn(nested, movedRegions);
      Region filled = WithNodesMoved(emptied, move.ToRegionId, movedNodes, leaving);
      bool isTouched = filled != region && (region.Id == move.ToRegionId || movedRegions.Contains(region.Id) || region.Nodes.Any(movedNodes.Contains));
      after.Add(isTouched && level is not null ? filled with { Home = level } : filled);
    }

    IReadOnlyList<Integration> broken = new RegionNesting(after).ConnectionsBrokenBy(integrations);
    return new WorkedOutMove(after, new RegionMoveDrops(dropped, broken));
  }

  // The regions that move by themselves. One inside another that moves goes along with it.
  private HashSet<ItemId> RegionsMovedBy(RegionMove move, RegionNesting nesting)
  {
    List<ItemId> asked = move.Items.Where(item => item.Owner.IsRegion).Select(item => item.Owner.RegionId!).ToList();
    foreach (ItemId id in asked)
    {
      Region region = regions[IndexOfRegion(id)];
      if (move.ToRegionId is not null)
      {
        RequireCanGoIn(region, regions[IndexOfRegion(move.ToRegionId)], nesting);
      }
    }

    return asked.Where(id => !asked.Any(other => nesting.IsInside(id, other))).ToHashSet();
  }

  private static void RequireCanGoIn(Region region, Region to, RegionNesting nesting)
  {
    if (region.Id == to.Id)
    {
      throw new DomainRuleException(string.Format(RegionInsideItselfFormat, region.Name));
    }

    if (nesting.IsInside(to.Id, region.Id))
    {
      throw new DomainRuleException(string.Format(RegionInOneInsideItFormat, region.Name, to.Name));
    }
  }

  // The nodes that move by themselves. One inside a region or node that moves goes along with it.
  private HashSet<PlacedNode> NodesMovedBy(RegionMove move, HashSet<ItemId> movedRegions, RegionNesting nesting)
  {
    HashSet<PlacedNode> asked = move.Items.Where(item => !item.Owner.IsRegion).Select(PlacedNodeOf).ToHashSet();
    HashSet<PlacedNode> moved = new HashSet<PlacedNode>();
    foreach (PlacedNode node in asked)
    {
      IReadOnlyList<PlacedNode> holders = HoldersOf(node);
      PlacedNode? placedHolder = holders.FirstOrDefault(holder => RegionHolding(holder) is not null);
      Region? region = RegionHolding(placedHolder ?? node);
      bool goesAlong = holders.Any(asked.Contains)
        || (region is not null && movedRegions.Any(id => region.Id == id || nesting.IsInside(region.Id, id)));
      if (goesAlong)
      {
        continue;
      }

      if (placedHolder is not null)
      {
        throw new DomainRuleException(string.Format(InsidePlacedNodeFormat, NameOf(node), NameOf(placedHolder), region!.Name));
      }

      if (move.ToRegionId is not null)
      {
        IndexOfRegion(move.ToRegionId);
        RequireNodeExists(node);
      }

      moved.Add(node);
    }

    return moved;
  }

  // A sub-region that leaves the region it divides has no shape of its own yet, so it gets one.
  private Region MovedInto(Region region, ItemId? toId, RegionNesting nesting)
  {
    ItemId? outerId = nesting.OuterOf(region.Id);
    if (outerId is null && region.ParentId == toId)
    {
      return region;
    }

    IReadOnlyList<RegionArrangement> arrangements = outerId is null
      ? Array.Empty<RegionArrangement>()
      : SizesAfterLeaving(regions[IndexOfRegion(outerId)], region);
    return region with
    {
      ParentId = toId,
      SubRegionNumber = null,
      Shape = region.Shape ?? RegionShape.Rectangle,
      Arrangements = arrangements,
    };
  }

  private static Region WithoutMiddleIn(Region region, HashSet<ItemId> movedRegions)
  {
    return region.MiddleRegionId is ItemId middleId && movedRegions.Contains(middleId) ? region with { MiddleRegionId = null } : region;
  }

  // A node already in the region it goes in keeps its place among the others.
  private static Region WithNodesMoved(Region region, ItemId? toId, HashSet<PlacedNode> moved, HashSet<PlacedNode> leaving)
  {
    if (region.Id == toId)
    {
      List<PlacedNode> kept = region.Nodes.Where(node => moved.Contains(node) || !leaving.Contains(node)).ToList();
      List<PlacedNode> joining = moved.Except(kept).ToList();
      return joining.Count == 0 && kept.Count == region.Nodes.Count ? region : region with { Nodes = kept.Concat(joining).ToList() };
    }

    return region.Nodes.Any(leaving.Contains) ? region with { Nodes = region.Nodes.Where(node => !leaving.Contains(node)).ToList() } : region;
  }

  // Takes out of their regions the placed items that are about to move into something that's in one.
  private void DropPlacementsBeforeMove(IReadOnlyList<RegionItem> items, RegionItem toParent)
  {
    HashSet<PlacedNode> leaving = PlacementsDroppedByMove(items, toParent).Select(placement => placement.Node).ToHashSet();
    if (leaving.Count == 0)
    {
      return;
    }

    for (int index = 0; index < regions.Count; index++)
    {
      regions[index] = WithNodesMoved(regions[index], null, new HashSet<PlacedNode>(), leaving);
    }
  }

  private IReadOnlyList<DroppedPlacement> PlacementsWhere(Func<PlacedNode, bool> isDropped)
  {
    return regions
      .SelectMany(region => region.Nodes.Where(isDropped).Select(node => new DroppedPlacement(region, node)))
      .ToList();
  }

  private Region? RegionHolding(PlacedNode node) => regions.FirstOrDefault(region => region.Nodes.Contains(node));

  // Everything a node is inside of, nearest first: for a code item, through both its namespace and its
  // folder or file.
  private IReadOnlyList<PlacedNode> HoldersOf(PlacedNode node)
  {
    List<PlacedNode> holders = new List<PlacedNode>();
    if (node.Key is not null)
    {
      holders.AddRange(CodeHoldersOf(node.Owner!, node.Key).Select(key => PlacedNode.ForCode(node.Owner!, key)));
      PlacedNode owner = PlacedNodeOf(new RegionItem(node.Owner!, null));
      holders.Add(owner);
      holders.AddRange(HoldersOf(owner));
    }
    else if (node.PackageName is not null)
    {
      if (GroupOfPackage(node.PackageName) is PackageGroup group)
      {
        holders.Add(PlacedNode.ForPackageGroup(group.Id));
      }
    }
    else if (node.Owner!.IsBuildUnit)
    {
      holders.Add(PlacedNode.ForComponent(node.Owner.ComponentId!));
    }

    return holders;
  }

  private List<CodeKey> CodeHoldersOf(CodeOwner owner, CodeKey key)
  {
    List<CodeKey> found = new List<CodeKey>();
    Queue<CodeKey> waiting = new Queue<CodeKey>(new[] { key });
    while (waiting.TryDequeue(out CodeKey? next))
    {
      CodeNode? node = CodeNodeOf(owner, next);
      foreach (CodeKey? parent in new[] { node?.NamespaceParent, node?.FolderParent })
      {
        if (parent is not null && !found.Contains(parent))
        {
          found.Add(parent);
          waiting.Enqueue(parent);
        }
      }
    }

    return found;
  }

  private void RequireNodeExists(PlacedNode node)
  {
    if (node.PackageName is not null)
    {
      RequirePackagesExist(new[] { node.PackageName });
      return;
    }

    CodeOwner owner = node.Owner!;
    if (node.Key is not null)
    {
      if (CodeNodeOf(owner, node.Key) is null)
      {
        throw new DomainRuleException(string.Format(NoSuchCodeItemReasonFormat, node.Key.Value));
      }
    }
    else if (owner.IsPackageGroup)
    {
      IndexOfPackageGroup(owner.PackageGroupId!);
    }
    else
    {
      RequireOwnerExists(owner);
    }
  }

  // The name a node goes by; its key or ID when it isn't here.
  private string NameOf(PlacedNode node)
  {
    if (node.PackageName is not null)
    {
      return node.PackageName;
    }

    CodeOwner owner = node.Owner!;
    if (node.Key is not null)
    {
      return CodeNodeOf(owner, node.Key)?.Name ?? node.Key.Value;
    }

    if (owner.IsPackageGroup)
    {
      return packageGroups.FirstOrDefault(group => group.Id == owner.PackageGroupId)?.Name ?? owner.PackageGroupId!.Value;
    }

    if (owner.IsExternalSystem)
    {
      return ExternalSystemWithId(owner.ExternalSystemId!).Name;
    }

    return owner.IsBuildUnit ? BuildUnitWithId(owner.ComponentId!, owner.BuildUnitId!).Name : ComponentWithId(owner.ComponentId!).Name;
  }

  // The regions after a move, and what it dropped.
  private sealed record WorkedOutMove(IReadOnlyList<Region> Regions, RegionMoveDrops Drops);
}
