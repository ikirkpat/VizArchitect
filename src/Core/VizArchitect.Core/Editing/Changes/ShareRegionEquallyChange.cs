using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Gives sub-regions of a region the same share of it on a map level.
/// </summary>
public sealed class ShareRegionEquallyChange : RegionChange
{
  private readonly ItemId id;
  private readonly IReadOnlyList<ItemId>? subRegionIds;
  private readonly MapLevelKey level;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="id">The ID of the region they divide.</param>
  /// <param name="subRegionIds">Their IDs; null for all of them.</param>
  /// <param name="level">The map level.</param>
  public ShareRegionEquallyChange(ItemId id, IReadOnlyList<ItemId>? subRegionIds, MapLevelKey level)
  {
    this.id = id;
    this.subRegionIds = subRegionIds;
    this.level = level;
  }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    system.ShareEqually(id, subRegionIds, level);
    return ChangeSummary.ForOne(ChangeAction.SharedEqually, ItemKind.Region, NameOf(id, system));
  }
}
