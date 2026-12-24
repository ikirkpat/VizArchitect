using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Puts external packages, by name, into a new package group. The next save writes the new group's
/// file, and the files of any groups the packages left.
/// </summary>
public sealed class AddPackageGroupChange : ISystemChange
{
  private readonly ItemId id;
  private readonly string name;
  private readonly string? description;
  private readonly IReadOnlyList<string> packageNames;
  private readonly MapLevelKey? home;
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="id">The group's ID.</param>
  /// <param name="name">The group's name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="packageNames">The names of the packages to put in it.</param>
  /// <param name="home">The map level it's made on; null when it's made off the map.</param>
  public AddPackageGroupChange(
    ItemId id,
    string name,
    string? description,
    IReadOnlyList<string> packageNames,
    MapLevelKey? home)
  {
    this.id = id;
    this.name = name;
    this.description = description;
    this.packageNames = packageNames;
    this.home = home;
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    IReadOnlyList<PackageGroup> before = system.PackageGroups.ToList();
    system.AddPackageGroup(id, name, description, packageNames, home);

    IEnumerable<ItemRef> groupsLeft = PackageGroupFiles.OfGroupsThatChanged(before, system.PackageGroups);
    filesToWrite = new[] { ItemRef.ForPackageGroup(id) }.Concat(groupsLeft).ToList();

    PackageGroup group = system.PackageGroups.Single(candidate => candidate.Id == id);
    Summary = ChangeSummary.ForMany(ChangeAction.Grouped, ItemKind.ExternalPackage, group.PackageNames, name);
  }
}
