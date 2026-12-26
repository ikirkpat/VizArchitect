using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Changes a package group's ID, name and description. The next save writes its file, and deletes
/// the file under its old ID if the ID changed. The file of the region it's in then follows.
/// </summary>
public sealed class EditPackageGroupChange : ISystemChange
{
  private readonly string name;
  private readonly string? description;
  private IReadOnlyList<ItemRef> filesToWrite;

  /// <summary>
  /// Creates the change for the package group that has <paramref name="currentId"/> now.
  /// </summary>
  /// <param name="currentId">The group's ID now.</param>
  /// <param name="id">Its new ID; the same as <paramref name="currentId"/> to keep it.</param>
  /// <param name="name">Its new name.</param>
  /// <param name="description">Its new description, or null for none.</param>
  public EditPackageGroupChange(ItemId currentId, ItemId id, string name, string? description)
  {
    CurrentId = currentId;
    Id = id;
    this.name = name;
    this.description = description;

    filesToWrite = new[] { ItemRef.ForPackageGroup(id) };
    FilesToDelete = currentId == id ? Array.Empty<ItemRef>() : new[] { ItemRef.ForPackageGroup(currentId) };
  }

  /// <summary>
  /// The group's ID before this change.
  /// </summary>
  public ItemId CurrentId { get; }

  /// <summary>
  /// The group's ID after this change; the same as <see cref="CurrentId"/> if it didn't change.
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
    string oldName = system.PackageGroups.FirstOrDefault(group => group.Id == CurrentId)?.Name ?? name;
    List<Region> regionsBefore = system.Regions.ToList();
    system.EditPackageGroup(CurrentId, Id, name, description);
    filesToWrite = filesToWrite.Concat(RegionFiles.OfRegionsThatChanged(regionsBefore, system.Regions)).ToList();
    Summary = ChangeSummary.ForEdit(ItemKind.PackageGroup, oldName, name);
  }
}
