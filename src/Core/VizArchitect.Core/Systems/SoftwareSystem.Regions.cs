using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The regions part of the system: the named areas drawn on the map to show its architecture. Every
/// rule about regions is checked here.
/// </summary>
public sealed partial class SoftwareSystem
{
  private const string NoRegionWithIdFormat = "There's no region with the ID \"{0}\".";
  private const string RegionIdTakenFormat = "Another region already has the ID \"{0}\".";
  private const string RegionNameTakenFormat = "Another region is already named \"{0}\".";
  private const string RegionInsideItselfFormat = "\"{0}\" can't be inside itself.";
  private const string BadSubRegionReason = "A sub-region has to be in another region, and can't be hollow.";
  private const string SolidCantSurroundFormat = "\"{0}\" isn't hollow, so it can't surround a region.";
  private const string SubRegionCantBeSurroundedFormat = "\"{0}\" is a sub-region, so it can't be surrounded.";
  private const string AlreadySurroundedFormat = "\"{0}\" is already surrounded by another region.";
  private const string ParentAndMiddleReason = "A region goes in another region or in one's middle, not both.";
  private const string NodePlacedTwiceReason = "A node in it is placed twice.";

  private readonly List<Region> regions = new List<Region>();

  /// <summary>
  /// The regions, in the order they were added.
  /// </summary>
  public IReadOnlyList<Region> Regions => regions;

  /// <summary>
  /// Adds a region.
  /// </summary>
  /// <param name="region">The region, with nothing placed in it.</param>
  /// <param name="outerId">The ID of the hollow region to put around it; null for none.</param>
  /// <exception cref="DomainRuleException">
  /// The name is blank, another region has the ID or name, there's no region with its parent's ID, it
  /// was given both a parent and a region around it, or it can't go in that one's middle. Nothing was
  /// changed.
  /// </exception>
  public void AddRegion(Region region, ItemId? outerId = null)
  {
    RequireRegionIsUnique(null, region.Id, region.Name);
    if (region.ParentId is not null)
    {
      IndexOfRegion(region.ParentId);
    }

    if (outerId is null)
    {
      regions.Add(region);
      return;
    }

    if (region.ParentId is not null)
    {
      throw new DomainRuleException(ParentAndMiddleReason);
    }

    IndexOfRegion(outerId);
    List<Region> after = regions.Append(region).ToList();
    if (new RegionSurrounding(after).WhyRefused(region.Id, outerId) is string reason)
    {
      throw new DomainRuleException(reason);
    }

    ReplaceRegions(PutInMiddle(after, region.Id, outerId));
  }

  /// <summary>
  /// The region with this ID.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no region with that ID.</exception>
  public Region RegionWithId(ItemId id) => regions[IndexOfRegion(id)];

  // Saved regions go through the same rules. A region may come before the ones it names, so what it
  // names is checked once they're all here.
  private void RestoreRegions(IEnumerable<Region> savedRegions)
  {
    foreach (Region region in savedRegions)
    {
      CheckSaved(region, () => RequireRegionIsUnique(null, region.Id, region.Name));
      regions.Add(region);
    }

    HashSet<PlacedNode> placed = new HashSet<PlacedNode>();
    HashSet<ItemId> middles = new HashSet<ItemId>();
    foreach (Region region in regions)
    {
      CheckSaved(region, () => RequireSavedRegionsExist(region));
      CheckSaved(region, () => RequireSavedMiddleFits(region, middles));
      CheckSaved(region, () => RequireSavedNodesFit(region, placed));
    }

    RegionNesting nesting = new RegionNesting(regions);
    foreach (Region region in regions)
    {
      if (nesting.IsInside(region.Id, region.Id))
      {
        throw new SavedRegionException(region.Id, string.Format(RegionInsideItselfFormat, region.Name));
      }
    }

    DropParentsOfSurroundedRegions(nesting);
  }

  private static void CheckSaved(Region region, Action check)
  {
    try
    {
      check();
    }
    catch (DomainRuleException exception)
    {
      throw new SavedRegionException(region.Id, exception.Message);
    }
  }

  private void RequireSavedRegionsExist(Region region)
  {
    if (region.ParentId is not null)
    {
      IndexOfRegion(region.ParentId);
    }

    if (region.MiddleRegionId is not null)
    {
      IndexOfRegion(region.MiddleRegionId);
    }

    if (region.IsSubRegion && (region.IsHollow || region.ParentId is null))
    {
      throw new DomainRuleException(BadSubRegionReason);
    }
  }

  private void RequireSavedMiddleFits(Region region, HashSet<ItemId> middles)
  {
    if (region.MiddleRegionId is null)
    {
      return;
    }

    if (!region.IsHollow)
    {
      throw new DomainRuleException(string.Format(SolidCantSurroundFormat, region.Name));
    }

    Region middle = regions[IndexOfRegion(region.MiddleRegionId)];
    if (middle.IsSubRegion)
    {
      throw new DomainRuleException(string.Format(SubRegionCantBeSurroundedFormat, middle.Name));
    }

    if (!middles.Add(middle.Id))
    {
      throw new DomainRuleException(string.Format(AlreadySurroundedFormat, middle.Name));
    }
  }

  // Code items, packages and package groups are kept when they aren't here: they may be on another
  // machine only.
  private void RequireSavedNodesFit(Region region, HashSet<PlacedNode> placed)
  {
    foreach (PlacedNode node in region.Nodes)
    {
      if (node.Key is null && node.Owner is CodeOwner owner)
      {
        RequireOwnerExists(owner);
      }

      if (!placed.Add(node))
      {
        throw new DomainRuleException(NodePlacedTwiceReason);
      }
    }
  }

  private void RequireOwnerExists(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      BuildUnitWithId(owner.ComponentId!, owner.BuildUnitId!);
    }
    else if (owner.IsComponent)
    {
      ComponentWithId(owner.ComponentId!);
    }
    else if (owner.IsExternalSystem)
    {
      IndexOfExternalSystem(owner.ExternalSystemId!);
    }
  }

  // A surrounded region is wherever the one around it is. A Git merge can leave it a parent too.
  private void DropParentsOfSurroundedRegions(RegionNesting nesting)
  {
    for (int index = 0; index < regions.Count; index++)
    {
      Region region = regions[index];
      if (region.ParentId is not null && nesting.OuterOf(region.Id) is not null)
      {
        regions[index] = region with { ParentId = null };
      }
    }
  }

  private int IndexOfRegion(ItemId id) => IndexIn(regions, id);

  private static int IndexIn(List<Region> regions, ItemId id)
  {
    int index = regions.FindIndex(region => region.Id == id);
    if (index < 0)
    {
      throw new DomainRuleException(string.Format(NoRegionWithIdFormat, id));
    }

    return index;
  }

  // A region's ID and name tell it apart from every other region.
  private void RequireRegionIsUnique(ItemId? ownId, ItemId id, string name)
  {
    IEnumerable<(ItemId Id, string Name)> others = regions.Where(region => region.Id != ownId).Select(region => (region.Id, region.Name));
    RequireIsUnique(others, id, name, RegionIdTakenFormat, RegionNameTakenFormat);
  }
}
