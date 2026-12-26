using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Removes a package group; its packages stay, in no group. The next save deletes the group's file,
/// and rewrites the region it was in.
/// </summary>
public sealed class RemovePackageGroupChange : ISystemChange
{
  private readonly ItemId id;
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="id">The group's ID.</param>
  public RemovePackageGroupChange(ItemId id)
  {
    this.id = id;
    FilesToDelete = new[] { ItemRef.ForPackageGroup(id) };
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    string? name = system.PackageGroups.FirstOrDefault(group => group.Id == id)?.Name;
    List<Region> regionsBefore = system.Regions.ToList();
    system.RemovePackageGroup(id);
    filesToWrite = RegionFiles.OfRegionsThatChanged(regionsBefore, system.Regions).ToList();
    Summary = ChangeSummary.ForOne(ChangeAction.Ungrouped, ItemKind.PackageGroup, name!);
  }
}
