using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Moves a sub-region to a new place among the others on a map level.
/// </summary>
public sealed class MoveSubRegionChange : RegionChange
{
  private readonly ItemId id;
  private readonly ItemId? afterId;
  private readonly MapLevelKey level;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="id">The sub-region's ID.</param>
  /// <param name="afterId">The ID of the one it goes after; null to go first.</param>
  /// <param name="level">The map level.</param>
  public MoveSubRegionChange(ItemId id, ItemId? afterId, MapLevelKey level)
  {
    this.id = id;
    this.afterId = afterId;
    this.level = level;
  }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    system.MoveSubRegion(id, afterId, level);
    return ChangeSummary.ForOne(ChangeAction.Reordered, ItemKind.Region, NameOf(id, system));
  }
}
