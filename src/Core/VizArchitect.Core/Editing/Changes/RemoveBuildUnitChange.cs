using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Removes a build unit from its component. The next save deletes its file.
/// </summary>
public sealed class RemoveBuildUnitChange : ISystemChange
{
  private readonly ItemId componentId;
  private readonly ItemId id;

  /// <summary>
  /// Creates the change.
  /// </summary>
  public RemoveBuildUnitChange(ItemId componentId, ItemId id)
  {
    this.componentId = componentId;
    this.id = id;
    FilesToDelete = new[] { ItemRef.ForBuildUnit(componentId, id) };
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system) => system.RemoveBuildUnit(componentId, id);
}
