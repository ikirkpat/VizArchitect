using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Puts nodes and regions in a region, or takes them out of theirs, all or none.
/// </summary>
public sealed class MoveToRegionChange : RegionChange
{
  private readonly RegionMove move;
  private readonly MapLevelKey level;
  private readonly IReadOnlyList<RegionPlace> places;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="move">The items, and where they go.</param>
  /// <param name="level">The map level it's made on.</param>
  /// <param name="places">How to arrange regions there.</param>
  public MoveToRegionChange(RegionMove move, MapLevelKey level, IReadOnlyList<RegionPlace> places)
  {
    this.move = move;
    this.level = level;
    this.places = places;
  }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    ChangeSummary summary = SummaryOf(system);
    system.MoveToRegion(move, level, places);
    return summary;
  }

  private ChangeSummary SummaryOf(SoftwareSystem system)
  {
    List<PlanItemRef> items = move.Items.Select(ItemOf).ToList();
    List<string> names = items.Select(item => PlanItemNames.Of(item, system)).ToList();
    List<ItemKind> kinds = items.Select(item => item.Kind).Distinct().ToList();
    ItemKind? kind = kinds.Count == 1 ? kinds[0] : null;
    if (move.ToRegionId is null)
    {
      return ChangeSummary.ForMany(ChangeAction.TakenOutOfRegion, kind, names);
    }

    return ChangeSummary.ForMany(ChangeAction.PlacedInRegion, kind, names, NameOf(move.ToRegionId, system));

    PlanItemRef ItemOf(RegionItem item)
    {
      if (item.Key is null)
      {
        return PlanItemRef.ForOwner(item.Owner);
      }

      CodeNode? node = system.CodeNodeOf(item.Owner, item.Key);
      ItemKind codeKind = node is null ? ItemKind.Type : SoftwareSystem.ItemKindOf(node.Kind);
      return PlanItemRef.ForCode(codeKind, item.Owner, item.Key);
    }
  }
}
