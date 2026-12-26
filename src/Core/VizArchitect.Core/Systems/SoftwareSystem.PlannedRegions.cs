using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Laying a plan's region changes over the system. Each sets what a region or placement ends up as, so the
/// steps that led there needn't be made again.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>
  /// The region a node is placed in, or null.
  /// </summary>
  public Region? RegionOf(PlacedNode node) => RegionHolding(node);

  /// <summary>
  /// Whether a node, or something it's inside of, is placed in this region or in one nested in it.
  /// </summary>
  public bool IsInRegion(PlacedNode node, ItemId regionId)
  {
    Region? holding = HoldersOf(node).Prepend(node).Select(RegionHolding).FirstOrDefault(region => region is not null);
    return holding is not null && (holding.Id == regionId || new RegionNesting(regions).IsNestedIn(holding.Id, regionId));
  }

  /// <summary>
  /// Adds a region a plan adds, as it ends up.
  /// </summary>
  /// <exception cref="DomainRuleException">It breaks a rule, or names a region that isn't here. Nothing was changed.</exception>
  public void AddPlannedRegion(Region region)
  {
    RequireRegionIsUnique(null, region.Id, region.Name);
    regions.Add(region);
    try
    {
      RequireFitsOtherRegions(region, regions);
    }
    catch (DomainRuleException)
    {
      regions.Remove(region);
      throw;
    }
  }

  /// <summary>
  /// Makes a region what a plan changes it to. What names it follows a new ID.
  /// </summary>
  /// <param name="currentId">The region's ID now.</param>
  /// <param name="changed">The region as it ends up.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such region, the result breaks a rule, or it names a region that isn't here. Nothing was changed.
  /// </exception>
  public void EditPlannedRegion(ItemId currentId, Region changed)
  {
    int index = IndexOfRegion(currentId);
    RequireRegionIsUnique(currentId, changed.Id, changed.Name);
    Region underItsOldId = changed with { Id = currentId };
    List<Region> after = regions.ToList();
    after[index] = underItsOldId;
    RequireFitsOtherRegions(underItsOldId, after);

    ReplaceRegions(after);
    if (changed.Id != currentId)
    {
      GiveNewId(currentId, changed.Id);
    }
  }

  /// <summary>
  /// Puts a node in the region a plan puts it in, or in none.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such node or region, or the node is inside one that's placed. Nothing was changed.
  /// </exception>
  public void PlacePlannedNode(PlacedNode node, ItemId? regionId)
  {
    if (regionId is null && RegionHolding(node) is null)
    {
      return;
    }

    CodeOwner owner = node.Owner ?? CodeOwner.ForPackage(node.PackageName!);
    RegionMove move = new RegionMove(new[] { new RegionItem(owner, node.Key) }, regionId);
    ReplaceRegions(WorkOut(move, null).Regions);
  }

  private void RequireFitsOtherRegions(Region region, List<Region> after)
  {
    RequireSavedRegionsExist(region);
    HashSet<ItemId> takenMiddles = after.Where(other => other.Id != region.Id).Select(other => other.MiddleRegionId).OfType<ItemId>().ToHashSet();
    RequireSavedMiddleFits(region, takenMiddles);
    if (new RegionNesting(after).IsInside(region.Id, region.Id))
    {
      throw new DomainRuleException(string.Format(RegionInsideItselfFormat, region.Name));
    }
  }
}
