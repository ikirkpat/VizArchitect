using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Removes a component. The next save deletes its file.
/// </summary>
public sealed class RemoveComponentChange : ISystemChange
{
  private readonly ItemId id;

  /// <summary>
  /// Creates the change.
  /// </summary>
  public RemoveComponentChange(ItemId id)
  {
    this.id = id;
    FilesToDelete = new[] { ItemRef.ForComponent(id) };
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system) => system.RemoveComponent(id);
}
