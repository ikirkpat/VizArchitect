using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Finds a map level to show a region on, for going to it from a list.
/// </summary>
public static class RegionLevels
{
  /// <summary>
  /// A level the region shows on: its home if it shows there, or else the first one that shows a node in it
  /// or in a region it goes with.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no region with that ID.</exception>
  public static MapLevelKey LevelShowing(ItemId regionId, SoftwareSystem system)
  {
    Region region = system.RegionWithId(regionId);
    RegionNesting nesting = new RegionNesting(system.Regions);
    IReadOnlyList<ItemId> layers = new RegionSurrounding(system.Regions).LayersOf(regionId);
    List<MapLevelKey> levels = system.Regions
      .Where(candidate => layers.Contains(candidate.Id) || layers.Any(layer => nesting.IsNestedIn(candidate.Id, layer)))
      .OrderByDescending(candidate => candidate.Id == regionId)
      .SelectMany(candidate => candidate.Nodes)
      .Select(node => LevelOf(node, system))
      .ToList();

    return levels.Count == 0 || levels.Contains(region.Home) ? region.Home : levels[0];
  }

  // The level a node is drawn on directly: the one showing the inside of what holds it.
  private static MapLevelKey LevelOf(PlacedNode node, SoftwareSystem system)
  {
    if (node.Key is null)
    {
      return node.Owner?.IsBuildUnit == true ? MapLevelKey.ForComponent(node.Owner.ComponentId!) : MapLevelKey.ForSystem();
    }

    CodeKey? parent = system.CodeNodeOf(node.Owner!, node.Key)?.ParentIn(PlanItemRef.RecordedGrouping);
    return MapLevelKey.ForBox(node.Owner!, parent);
  }
}
