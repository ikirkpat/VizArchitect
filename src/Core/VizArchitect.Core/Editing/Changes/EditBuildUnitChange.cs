using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Changes a build unit's ID, name, description, code path and language adapter. The next save writes its file, and
/// deletes the file under its old ID if the ID changed. A new ID also rewrites the files of build
/// units whose links point at it.
/// </summary>
public sealed class EditBuildUnitChange : ISystemChange
{
  private readonly string name;
  private readonly string? description;
  private readonly CodePath? codePath;
  private readonly ItemId? languageAdapterId;
  private IReadOnlyList<ItemRef> filesToWrite;

  /// <summary>
  /// Creates the change for the build unit that has <paramref name="currentId"/> now in the
  /// component with <paramref name="componentId"/>.
  /// </summary>
  public EditBuildUnitChange(
    ItemId componentId,
    ItemId currentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId = null)
  {
    ComponentId = componentId;
    CurrentId = currentId;
    Id = id;
    this.name = name;
    this.description = description;
    this.codePath = codePath;
    this.languageAdapterId = languageAdapterId;

    filesToWrite = new[] { ItemRef.ForBuildUnit(componentId, id) };
    FilesToDelete = FilesDeletedWhenIdChanges(componentId, currentId, id);
  }

  /// <summary>
  /// The ID of the component the build unit is in.
  /// </summary>
  public ItemId ComponentId { get; }

  /// <summary>
  /// The build unit's ID before this change.
  /// </summary>
  public ItemId CurrentId { get; }

  /// <summary>
  /// The build unit's ID after this change; the same as <see cref="CurrentId"/> if it didn't change.
  /// </summary>
  public ItemId Id { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    LinkEnd before = LinkEnd.ForBuildUnit(ComponentId, CurrentId);
    IReadOnlyList<LinkEnd> sources = system.SourcesLinkingTo(before);
    system.EditBuildUnit(ComponentId, CurrentId, Id, name, description, codePath, languageAdapterId);
    if (CurrentId == Id)
    {
      return;
    }

    filesToWrite = filesToWrite.Concat(LinkFiles.Of(sources)).ToList();
  }

  private static IReadOnlyList<ItemRef> FilesDeletedWhenIdChanges(ItemId componentId, ItemId currentId, ItemId id)
  {
    if (currentId == id)
    {
      return Array.Empty<ItemRef>();
    }

    return new[] { ItemRef.ForBuildUnit(componentId, currentId) };
  }
}
