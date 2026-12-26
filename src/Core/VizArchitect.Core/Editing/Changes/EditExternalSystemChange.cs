using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Changes an external system's ID, name and description. The next save writes its file, and
/// deletes the file under its old ID if the ID changed. A new ID also rewrites the files of the
/// systems whose links point at it.
/// </summary>
public sealed class EditExternalSystemChange : ISystemChange
{
  private readonly string name;
  private readonly string? description;
  private IReadOnlyList<ItemRef> filesToWrite;

  /// <summary>
  /// Creates the change for the external system that has <paramref name="currentId"/> now.
  /// </summary>
  public EditExternalSystemChange(ItemId currentId, ItemId id, string name, string? description)
  {
    CurrentId = currentId;
    Id = id;
    this.name = name;
    this.description = description;

    filesToWrite = new[] { ItemRef.ForExternalSystem(id) };
    FilesToDelete = FilesDeletedWhenIdChanges(currentId, id);
  }

  /// <summary>
  /// The external system's ID before this change.
  /// </summary>
  public ItemId CurrentId { get; }

  /// <summary>
  /// The external system's ID after this change; the same as <see cref="CurrentId"/> if it didn't
  /// change.
  /// </summary>
  public ItemId Id { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    LinkEnd before = LinkEnd.ForExternalSystem(CurrentId);
    IReadOnlyList<LinkEnd> sources = system.SourcesLinkingTo(before);
    string oldName = system.ExternalSystems.Single(external => external.Id == CurrentId).Name;
    List<Region> regionsBefore = system.Regions.ToList();
    system.EditExternalSystem(CurrentId, Id, name, description);
    Summary = ChangeSummary.ForEdit(ItemKind.ExternalSystem, oldName, name);
    if (CurrentId == Id)
    {
      return;
    }

    filesToWrite = filesToWrite.Concat(LinkFiles.Of(sources)).Concat(RegionFiles.OfRegionsThatChanged(regionsBefore, system.Regions)).ToList();
  }

  private static IReadOnlyList<ItemRef> FilesDeletedWhenIdChanges(ItemId currentId, ItemId id)
  {
    if (currentId == id)
    {
      return Array.Empty<ItemRef>();
    }

    return new[] { ItemRef.ForExternalSystem(currentId) };
  }
}
