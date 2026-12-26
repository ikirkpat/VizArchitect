using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Works out a plan's edits for a change to regions, from the shown system before and after it. A change
/// can touch many regions, nodes and connections, so it's made on a copy first and compared.
/// </summary>
public static class RegionPlanEdits
{
  private static readonly IReadOnlyDictionary<string, string?> NoFields = new Dictionary<string, string?>();

  /// <summary>
  /// The edits that turn the regions of one system into those of the other.
  /// </summary>
  /// <param name="before">The shown system.</param>
  /// <param name="after">A copy of it with the change made.</param>
  /// <param name="renamed">The ID the change gave a region, with the one it had; null for none.</param>
  /// <exception cref="DomainRuleException">A node went in a region the plan removes.</exception>
  public static IReadOnlyList<PlanEdit> Between(SoftwareSystem before, SoftwareSystem after, (ItemId From, ItemId To)? renamed = null)
  {
    SoftwareSystem compared = renamed is (ItemId from, ItemId to) && from != to ? WithNewId(before, from, to) : before;
    ItemId OldIdOf(ItemId id) => renamed is (ItemId oldId, ItemId newId) && newId == id ? oldId : id;

    List<PlanEdit> edits = AddsBetween(compared, after)
      .Concat(ChangesBetween(compared, after, before, OldIdOf))
      .Concat(PlacementsBetween(compared, after, before, OldIdOf))
      .Concat(DroppedLinks(compared, after))
      .Concat(RemovesBetween(compared, after))
      .ToList();

    // The later edits name the region by its new ID.
    return edits.OrderBy(edit => edit.Item.Kind != ItemKind.Region || edit.Item.IsLink || edit.Item.Id != renamed?.From).ToList();
  }

  private static SoftwareSystem WithNewId(SoftwareSystem before, ItemId from, ItemId to)
  {
    SoftwareSystem renamed = before.Copy();
    Region region = renamed.RegionWithId(from);
    renamed.EditPlannedRegion(from, region with { Id = to });
    return renamed;
  }

  private static IEnumerable<PlanEdit> AddsBetween(SoftwareSystem before, SoftwareSystem after)
  {
    return after.Regions
      .Where(region => !HasRegion(before, region.Id))
      .Select(region => new PlanEdit(PlanEditKind.Add, PlanItemRef.ForRegion(region.Id), RegionFields.Of(region)));
  }

  private static IEnumerable<PlanEdit> RemovesBetween(SoftwareSystem before, SoftwareSystem after)
  {
    return before.Regions
      .Where(region => !HasRegion(after, region.Id))
      .Select(region => new PlanEdit(PlanEditKind.Remove, PlanItemRef.ForRegion(region.Id), NoFields));
  }

  private static IEnumerable<PlanEdit> ChangesBetween(SoftwareSystem before, SoftwareSystem after, SoftwareSystem shown, Func<ItemId, ItemId> oldIdOf)
  {
    foreach (Region region in after.Regions.Where(region => HasRegion(before, region.Id)))
    {
      IReadOnlyDictionary<string, string?> fields = RegionFields.Of(region);
      IReadOnlyDictionary<string, string?> fieldsBefore = RegionFields.Of(before.RegionWithId(region.Id));
      List<string> changed = fields.Keys.Union(fieldsBefore.Keys)
        .Where(name => fields.GetValueOrDefault(name) != fieldsBefore.GetValueOrDefault(name))
        .ToList();
      PlanItemRef item = PlanItemRef.ForRegion(oldIdOf(region.Id));

      // Taking something out of a removed region doesn't bring it back.
      bool isLeftAlone = shown.IsRemoved(item) && !changed.Any(PlanFields.IsChange);
      bool isRenamed = item.Id != region.Id;
      if (isRenamed || (changed.Count > 0 && !isLeftAlone))
      {
        yield return new PlanEdit(PlanEditKind.Edit, item, fields);
      }
    }
  }

  private static IEnumerable<PlanEdit> PlacementsBetween(SoftwareSystem before, SoftwareSystem after, SoftwareSystem shown, Func<ItemId, ItemId> oldIdOf)
  {
    IEnumerable<PlacedNode> nodes = after.Regions.Concat(before.Regions).SelectMany(region => region.Nodes).Distinct();
    foreach (PlacedNode node in nodes)
    {
      ItemId? regionId = after.RegionOf(node)?.Id;
      if (regionId == before.RegionOf(node)?.Id)
      {
        continue;
      }

      if (regionId is not null && shown.IsRemoved(PlanItemRef.ForRegion(oldIdOf(regionId))))
      {
        throw new DomainRuleException(PlanEditor.RemovedItemReason);
      }

      Dictionary<string, string?> fields = new Dictionary<string, string?> { [PlanFields.RegionId] = regionId?.Value };
      yield return new PlanEdit(PlanEditKind.Edit, PlanItemRef.ForRegionPlacement(node), fields);
    }
  }

  // The connections of a region that's gone go with it, and need no edit.
  private static IEnumerable<PlanEdit> DroppedLinks(SoftwareSystem before, SoftwareSystem after)
  {
    return before.Integrations
      .Except(after.Integrations)
      .Where(link => HasRegion(after, link.Source.Id!) && HasRegion(after, link.Target.Id!))
      .Select(link => new PlanEdit(PlanEditKind.Remove, PlanItemRef.ForLink(link), NoFields));
  }

  private static bool HasRegion(SoftwareSystem system, ItemId id) => system.Regions.Any(region => region.Id == id);
}
