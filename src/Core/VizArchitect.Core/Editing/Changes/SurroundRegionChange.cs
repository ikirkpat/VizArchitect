using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Puts a region in another's hollow middle, or takes it out.
/// </summary>
public sealed class SurroundRegionChange : RegionChange
{
  private readonly ItemId id;
  private readonly ItemId? outerId;
  private readonly MapLevelKey level;
  private readonly IReadOnlyList<RegionPlace> places;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="id">The region's ID.</param>
  /// <param name="outerId">The ID of the region to put around it; null to take it out.</param>
  /// <param name="level">The map level it's done on.</param>
  /// <param name="places">How to arrange regions afterwards.</param>
  public SurroundRegionChange(ItemId id, ItemId? outerId, MapLevelKey level, IReadOnlyList<RegionPlace> places)
  {
    this.id = id;
    this.outerId = outerId;
    this.level = level;
    this.places = places;
  }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    ItemId? oldOuterId = new RegionSurrounding(system.Regions).OuterOf(id);
    system.SurroundRegion(id, outerId, level, places);

    ChangeAction action = outerId is null ? ChangeAction.TakenOutOfMiddle : ChangeAction.PutInMiddle;
    string? targetName = (outerId ?? oldOuterId) is ItemId targetId ? NameOf(targetId, system) : null;
    return ChangeSummary.ForOne(action, ItemKind.Region, NameOf(id, system), targetName);
  }
}
