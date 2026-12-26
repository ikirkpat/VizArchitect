using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Moves external packages, by name, into a package group, or out of their groups. The next save
/// writes the file of every group whose packages changed, and of every region one left.
/// </summary>
public sealed class MovePackagesToGroupChange : ISystemChange
{
  private readonly IReadOnlyList<string> packageNames;
  private readonly ItemId? groupId;
  private readonly MapLevelKey? home;
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="packageNames">The names of the packages to move.</param>
  /// <param name="groupId">The group to put them in; null to take them out of their groups.</param>
  /// <param name="home">The map level the move is made on; null when it's made off the map.</param>
  public MovePackagesToGroupChange(IReadOnlyList<string> packageNames, ItemId? groupId, MapLevelKey? home)
  {
    this.packageNames = packageNames;
    this.groupId = groupId;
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
    List<Region> regionsBefore = system.Regions.ToList();
    PackageGroup? left = packageNames.Select(system.GroupOfPackage).FirstOrDefault(group => group is not null);
    system.MovePackagesToGroup(packageNames, groupId, home);

    IEnumerable<ItemRef> regionFiles = RegionFiles.OfRegionsThatChanged(regionsBefore, system.Regions);
    filesToWrite = PackageGroupFiles.OfGroupsThatChanged(before, system.PackageGroups).Concat(regionFiles).ToList();
    Summary = SummaryOf(system, left);
  }

  // Joining names the group joined; leaving names the group left.
  private ChangeSummary SummaryOf(SoftwareSystem system, PackageGroup? left)
  {
    if (groupId is null)
    {
      return ChangeSummary.ForMany(ChangeAction.LeftGroup, ItemKind.ExternalPackage, packageNames, left?.Name);
    }

    PackageGroup joined = system.PackageGroups.Single(group => group.Id == groupId);
    return ChangeSummary.ForMany(ChangeAction.JoinedGroup, ItemKind.ExternalPackage, packageNames, joined.Name);
  }
}
