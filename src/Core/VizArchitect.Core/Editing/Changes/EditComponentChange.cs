using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Changes a component's ID, name and description. The next save writes its file, and deletes the
/// file under its old ID if the ID changed. A new ID also rewrites its build units' files under the
/// new ID and deletes the old ones, since their file names carry the component's ID.
/// </summary>
public sealed class EditComponentChange : ISystemChange
{
  private readonly string name;
  private readonly string? description;
  private IReadOnlyList<ItemRef> filesToWrite;
  private IReadOnlyList<ItemRef> filesToDelete;

  /// <summary>
  /// Creates the change for the component that has <paramref name="currentId"/> now.
  /// </summary>
  public EditComponentChange(ItemId currentId, ItemId id, string name, string? description)
  {
    CurrentId = currentId;
    Id = id;
    this.name = name;
    this.description = description;

    filesToWrite = new[] { ItemRef.ForComponent(id) };
    filesToDelete = FilesDeletedWhenIdChanges(currentId, id);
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
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete => filesToDelete;

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    IReadOnlyList<BuildUnitRef> outsideSources = system.SourcesLinkingInto(CurrentId);
    system.EditComponent(CurrentId, Id, name, description);
    if (CurrentId == Id)
    {
      return;
    }

    Component component = system.Components.Single(candidate => candidate.Id == Id);
    List<ItemId> buildUnitIds = component.BuildUnits.Select(buildUnit => buildUnit.Id).ToList();
    filesToWrite = filesToWrite
      .Concat(BuildUnitFiles(Id, buildUnitIds))
      .Concat(LinkFiles.Of(outsideSources))
      .ToList();
    filesToDelete = filesToDelete.Concat(BuildUnitFiles(CurrentId, buildUnitIds)).ToList();
  }

  private static IEnumerable<ItemRef> BuildUnitFiles(ItemId componentId, List<ItemId> buildUnitIds)
  {
    return buildUnitIds.Select(buildUnitId => ItemRef.ForBuildUnit(componentId, buildUnitId));
  }

  private static IReadOnlyList<ItemRef> FilesDeletedWhenIdChanges(ItemId currentId, ItemId id)
  {
    if (currentId == id)
    {
      return Array.Empty<ItemRef>();
    }

    return new[] { ItemRef.ForComponent(currentId) };
  }
}
