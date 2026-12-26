using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Removes a region, with the regions nested in it and their connections. Their nodes stay in the system.
/// </summary>
public sealed class RemoveRegionChange : RegionChange
{
  private readonly ItemId id;

  /// <summary>
  /// Creates the change.
  /// </summary>
  public RemoveRegionChange(ItemId id)
  {
    this.id = id;
  }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    string name = NameOf(id, system);
    system.RemoveRegion(id);
    return ChangeSummary.ForOne(ChangeAction.Removed, ItemKind.Region, name);
  }
}
