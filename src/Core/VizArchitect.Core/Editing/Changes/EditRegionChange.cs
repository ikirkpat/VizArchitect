using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Changes a region's ID, name, description, shape and color.
/// </summary>
public sealed class EditRegionChange : RegionChange
{
  private readonly string name;
  private readonly string? description;
  private readonly RegionShape? shape;
  private readonly bool isHollow;
  private readonly RegionColor color;

  /// <summary>
  /// Creates the change for the region that has <paramref name="currentId"/> now.
  /// </summary>
  public EditRegionChange(ItemId currentId, ItemId id, string name, string? description, RegionShape? shape, bool isHollow, RegionColor color)
  {
    CurrentId = currentId;
    Id = id;
    this.name = name;
    this.description = description;
    this.shape = shape;
    this.isHollow = isHollow;
    this.color = color;
  }

  /// <summary>
  /// The region's ID before this change.
  /// </summary>
  public ItemId CurrentId { get; }

  /// <summary>
  /// The region's ID after this change; the same as <see cref="CurrentId"/> if it didn't change.
  /// </summary>
  public ItemId Id { get; }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    string oldName = NameOf(CurrentId, system);
    system.EditRegion(CurrentId, Id, name, description, shape, isHollow, color);
    return ChangeSummary.ForEdit(ItemKind.Region, oldName, name);
  }
}
