using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Changes a component's ID, name and description. The next save writes its file, and deletes the
/// file under its old ID if the ID changed.
/// </summary>
public sealed class EditComponentChange : ISystemChange
{
  private readonly string name;
  private readonly string? description;

  /// <summary>
  /// Creates the change for the component that has <paramref name="currentId"/> now.
  /// </summary>
  public EditComponentChange(ItemId currentId, ItemId id, string name, string? description)
  {
    CurrentId = currentId;
    Id = id;
    this.name = name;
    this.description = description;

    FilesToWrite = new[] { ItemRef.ForComponent(id) };
    FilesToDelete = FilesDeletedWhenIdChanges(currentId, id);
  }

  /// <summary>
  /// The component's ID before this change.
  /// </summary>
  public ItemId CurrentId { get; }

  /// <summary>
  /// The component's ID after this change; the same as <see cref="CurrentId"/> if it didn't change.
  /// </summary>
  public ItemId Id { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system) => system.EditComponent(CurrentId, Id, name, description);

  private static IReadOnlyList<ItemRef> FilesDeletedWhenIdChanges(ItemId currentId, ItemId id)
  {
    if (currentId == id)
    {
      return Array.Empty<ItemRef>();
    }

    return new[] { ItemRef.ForComponent(currentId) };
  }
}
