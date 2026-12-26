using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Puts a map level's regions on it: works out which ones it shows, and moves each box placed in a
/// region out of its parent box and into the region's. Made for one level, so each placement is
/// looked up by its box and never searched for.
/// </summary>
internal sealed class RegionPlacer
{
  private readonly SoftwareSystem system;
  private readonly CodeIndex index;
  private readonly MapLevelKey level;
  private readonly IReadOnlySet<CodeBoxKey> collapsed;
  private readonly RegionSurrounding surrounding;
  private readonly RegionNesting nesting;
  private readonly Dictionary<PlacedNode, ItemId> regionByNode = new Dictionary<PlacedNode, ItemId>();
  private readonly Dictionary<string, string> packageNamesByKey;
  private readonly HashSet<string> packageNames;
  private readonly ILookup<ItemId?, Region> regionsByParent;
  private readonly Dictionary<CodeBoxKey, CodeBoxKey> closedRegionsByContent = new Dictionary<CodeBoxKey, CodeBoxKey>();

  /// <summary>
  /// Creates a placer for one map level.
  /// </summary>
  /// <param name="system">The system drawn.</param>
  /// <param name="index">The system's code, indexed.</param>
  /// <param name="level">The map level.</param>
  /// <param name="collapsed">The boxes the user collapsed. A region is open unless it's one of them.</param>
  public RegionPlacer(SoftwareSystem system, CodeIndex index, MapLevelKey level, IReadOnlySet<CodeBoxKey> collapsed)
  {
    this.system = system;
    this.index = index;
    this.level = level;
    this.collapsed = collapsed;
    surrounding = new RegionSurrounding(system.Regions);
    nesting = new RegionNesting(system.Regions);
    packageNamesByKey = system.ExternalPackages.ToDictionary(package => package.Key, package => package.Name);
    packageNames = packageNamesByKey.Values.ToHashSet(StringComparer.OrdinalIgnoreCase);
    regionsByParent = system.Regions.ToLookup(region => nesting.ParentOf(region.Id));

    foreach (Region region in system.Regions)
    {
      foreach (PlacedNode node in region.Nodes)
      {
        regionByNode.TryAdd(node, region.Id);
      }
    }
  }

  /// <summary>
  /// The level's boxes with its regions: each placed box in its region instead of its parent box, and
  /// each region in the one it's nested in. An onion's layers are side by side. A closed region's box holds
  /// nothing. On an opened region's level, that region has no box: what's right in it is on the map itself.
  /// </summary>
  public IReadOnlyList<CodeMapBox> InRegions(IReadOnlyList<CodeMapBox> boxes)
  {
    Dictionary<ItemId, List<CodeMapBox>> placed = new Dictionary<ItemId, List<CodeMapBox>>();
    List<CodeMapBox> rest = TakeOutPlaced(boxes, placed);
    HashSet<ItemId> shown = OpenedRegionId is null ? ShownOn(placed.Keys) : NestedIn(OpenedRegionId);

    return rest.Concat(BoxesOfRegionsIn(OpenedRegionId, shown, placed).Select(Closed)).ToList();
  }

  /// <summary>
  /// The closed region's box that hides a box, once <see cref="InRegions"/> has placed the boxes; null when
  /// none does. Inside several closed ones, it's the outermost.
  /// </summary>
  public CodeBoxKey? InClosedRegion(CodeBoxKey box) => closedRegionsByContent.GetValueOrDefault(box);

  private ItemId? OpenedRegionId => level.Owner?.RegionId;

  // An opened region shows every region nested in it, even an empty one.
  private HashSet<ItemId> NestedIn(ItemId regionId)
  {
    return system.Regions.Select(region => region.Id).Where(id => nesting.IsNestedIn(id, regionId)).ToHashSet();
  }

  // A region's box without its contents when it's closed, and so on for the regions in an open one.
  private CodeMapBox Closed(CodeMapBox box)
  {
    if (!box.Key.Owner.IsRegion)
    {
      return box;
    }

    if (!collapsed.Contains(box.Key))
    {
      return box with { Children = box.Children.Select(Closed).ToList() };
    }

    NoteHidden(box.Children, box.Key);
    return box with { IsExpanded = false, Children = Array.Empty<CodeMapBox>() };
  }

  private void NoteHidden(IReadOnlyList<CodeMapBox> boxes, CodeBoxKey closedRegion)
  {
    foreach (CodeMapBox box in boxes)
    {
      closedRegionsByContent[box.Key] = closedRegion;
      NoteHidden(box.Children, closedRegion);
    }
  }

  // A region shows when a box placed in it is drawn here, or it's empty and this is its home level;
  // and with it, the regions around it and every other layer of its onion.
  private HashSet<ItemId> ShownOn(IEnumerable<ItemId> regionsWithBoxes)
  {
    IEnumerable<ItemId> emptyAtHome = system.Regions
      .Where(region => region.Home == level && IsEmpty(region))
      .Select(region => region.Id);

    HashSet<ItemId> shown = new HashSet<ItemId>();
    Stack<ItemId> waiting = new Stack<ItemId>(regionsWithBoxes.Concat(emptyAtHome));
    while (waiting.TryPop(out ItemId? id))
    {
      if (!shown.Add(id))
      {
        continue;
      }

      foreach (ItemId layer in surrounding.LayersOf(id))
      {
        waiting.Push(layer);
      }

      if (nesting.ParentOf(id) is ItemId parentId)
      {
        waiting.Push(parentId);
      }
    }

    return shown;
  }

  // Whether no level can show anything in it: it holds no region, and none of its nodes is here.
  private bool IsEmpty(Region region) => !regionsByParent[region.Id].Any() && !region.Nodes.Any(IsHere);

  private bool IsHere(PlacedNode node)
  {
    if (node.PackageName is not null)
    {
      return packageNames.Contains(node.PackageName);
    }

    if (node.Key is not null)
    {
      return index.NodeOf(node.Owner!, node.Key) is not null;
    }

    return !node.Owner!.IsPackageGroup || system.PackageGroups.Any(group => group.Id == node.Owner.PackageGroupId);
  }

  // The boxes without the placed ones, which are added to their regions' lists. A placed box goes
  // whole: nothing inside it can be placed elsewhere.
  private List<CodeMapBox> TakeOutPlaced(IReadOnlyList<CodeMapBox> boxes, Dictionary<ItemId, List<CodeMapBox>> placed)
  {
    List<CodeMapBox> rest = new List<CodeMapBox>();
    foreach (CodeMapBox box in boxes)
    {
      if (RegionOf(box) is ItemId regionId && regionId != OpenedRegionId)
      {
        AddTo(placed, regionId, box);
        continue;
      }

      List<CodeMapBox> children = TakeOutPlaced(box.Children, placed);
      bool isEmptiedContext = box.IsContext && box.Children.Count > 0 && children.Count == 0;
      if (!isEmptiedContext)
      {
        rest.Add(box with { Children = children });
      }
    }

    return rest;
  }

  private static void AddTo(Dictionary<ItemId, List<CodeMapBox>> placed, ItemId regionId, CodeMapBox box)
  {
    if (!placed.TryGetValue(regionId, out List<CodeMapBox>? boxes))
    {
      boxes = new List<CodeMapBox>();
      placed[regionId] = boxes;
    }

    boxes.Add(box);
  }

  // The region a box is placed in. A box around the scope is only here to say where things are, so
  // it's left where it is.
  private ItemId? RegionOf(CodeMapBox box)
  {
    if (box.IsContext && HoldsTheScope(box.Key))
    {
      return null;
    }

    return NodeOf(box.Key) is PlacedNode node ? regionByNode.GetValueOrDefault(node) : null;
  }

  private bool HoldsTheScope(CodeBoxKey box)
  {
    if (level.Owner is not CodeOwner scopeOwner)
    {
      return false;
    }

    if (box.Owner.IsComponent)
    {
      return box.Owner.ComponentId == scopeOwner.ComponentId;
    }

    return box.Owner == scopeOwner && (box.Key is null || IsScopeOrAroundIt(scopeOwner, box.Key));
  }

  private bool IsScopeOrAroundIt(CodeOwner scopeOwner, CodeKey key)
  {
    if (level.Key is null)
    {
      return false;
    }

    return key == level.Key
      || index.AncestorsOf(scopeOwner, level.Key, CodeGrouping.Namespace).Contains(key)
      || index.AncestorsOf(scopeOwner, level.Key, CodeGrouping.Folder).Contains(key);
  }

  private PlacedNode? NodeOf(CodeBoxKey box)
  {
    CodeOwner owner = box.Owner;
    if (box.Key is not null)
    {
      return PlacedNode.ForCode(owner, box.Key);
    }

    if (owner.PackageKey is string packageKey)
    {
      return PlacedNode.ForPackage(packageNamesByKey[packageKey]);
    }

    if (owner.IsBuildUnit)
    {
      return PlacedNode.ForBuildUnit(owner.ComponentId!, owner.BuildUnitId!);
    }

    if (owner.IsComponent)
    {
      return PlacedNode.ForComponent(owner.ComponentId!);
    }

    if (owner.IsPackageGroup)
    {
      return PlacedNode.ForPackageGroup(owner.PackageGroupId!);
    }

    return owner.IsExternalSystem ? PlacedNode.ForExternalSystem(owner.ExternalSystemId!) : null;
  }

  // The boxes of the shown regions right inside a region, or in none for a null ID: sub-regions
  // last, in their order here.
  private IEnumerable<CodeMapBox> BoxesOfRegionsIn(ItemId? parentId, HashSet<ItemId> shown, Dictionary<ItemId, List<CodeMapBox>> placed)
  {
    foreach (Region region in regionsByParent[parentId].Where(region => !region.IsSubRegion && shown.Contains(region.Id)))
    {
      yield return RegionBox(region, null, shown, placed);
    }

    if (parentId is null)
    {
      yield break;
    }

    IReadOnlyList<Region> subRegions = new RegionDivision(regionsByParent[parentId].ToList(), parentId).OrderOn(level);
    for (int position = 0; position < subRegions.Count; position++)
    {
      if (shown.Contains(subRegions[position].Id))
      {
        yield return RegionBox(subRegions[position], position + 1, shown, placed);
      }
    }
  }

  private CodeMapBox RegionBox(Region region, int? subRegionOrder, HashSet<ItemId> shown, Dictionary<ItemId, List<CodeMapBox>> placed)
  {
    IEnumerable<CodeMapBox> nodes = placed.TryGetValue(region.Id, out List<CodeMapBox>? boxes) ? boxes : Array.Empty<CodeMapBox>();
    List<CodeMapBox> children = nodes.Concat(BoxesOfRegionsIn(region.Id, shown, placed)).ToList();
    RegionArrangement? arrangement = region.Arrangements.FirstOrDefault(candidate => candidate.Level == level);
    RegionLook look = new RegionLook(region.Shape, region.IsHollow, region.Color, arrangement, subRegionOrder, region.MiddleRegionId);

    return new CodeMapBox(
      new CodeBoxKey(CodeOwner.ForRegion(region.Id), null),
      region.Name,
      CodeMapBuilder.RegionKindLabel,
      null,
      CodeOwnership.Viewed,
      true,
      true,
      false,
      children,
      null,
      Distance: children.Select(child => child.Distance).DefaultIfEmpty(ScopeDistance.InScope).Min(),
      Region: look);
  }
}
