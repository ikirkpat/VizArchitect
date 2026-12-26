using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Adds a sub-region to a region, after its others.
/// </summary>
public sealed class AddSubRegionChange : RegionChange
{
  private readonly Region region;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="region">The sub-region, with the region it divides as its parent.</param>
  public AddSubRegionChange(Region region)
  {
    this.region = region;
  }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    system.AddSubRegion(region);
    return ChangeSummary.ForOne(ChangeAction.Added, ItemKind.Region, region.Name);
  }
}
