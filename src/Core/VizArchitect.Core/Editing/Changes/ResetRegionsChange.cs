using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Clears how regions are arranged on a map level, so the map's layout places them again.
/// </summary>
public sealed class ResetRegionsChange : RegionChange
{
  private readonly MapLevelKey level;
  private readonly IReadOnlyList<ItemId>? regionIds;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="level">The map level.</param>
  /// <param name="regionIds">The regions; null for every region arranged there.</param>
  public ResetRegionsChange(MapLevelKey level, IReadOnlyList<ItemId>? regionIds)
  {
    this.level = level;
    this.regionIds = regionIds;
  }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    List<string> names = system.RegionsArrangedOn(level, regionIds).Select(region => region.Name).ToList();
    system.ResetRegions(level, regionIds);
    return ChangeSummary.ForMany(ChangeAction.LayoutReset, ItemKind.Region, names);
  }
}
