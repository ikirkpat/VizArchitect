using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Fits a nested region to the one it's in, as a sub-region.
/// </summary>
public sealed class MakeSubRegionChange : RegionChange
{
  private readonly ItemId id;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="id">The region's ID.</param>
  public MakeSubRegionChange(ItemId id)
  {
    this.id = id;
  }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    system.MakeSubRegion(id);
    return ChangeSummary.ForOne(ChangeAction.MadeSubRegion, ItemKind.Region, NameOf(id, system));
  }
}
