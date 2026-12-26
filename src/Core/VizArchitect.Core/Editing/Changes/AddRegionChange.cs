using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Adds a region with nothing in it, in another's hollow middle when one is named.
/// </summary>
public sealed class AddRegionChange : RegionChange
{
  private readonly Region region;
  private readonly ItemId? outerId;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="region">The region to add.</param>
  /// <param name="outerId">The ID of the hollow region to put around it; null for none.</param>
  public AddRegionChange(Region region, ItemId? outerId = null)
  {
    this.region = region;
    this.outerId = outerId;
  }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    system.AddRegion(region, outerId);
    return ChangeSummary.ForOne(ChangeAction.Added, ItemKind.Region, region.Name);
  }
}
