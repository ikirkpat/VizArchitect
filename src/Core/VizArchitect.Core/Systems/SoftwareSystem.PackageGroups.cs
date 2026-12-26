using VizArchitect.Core.Planning;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The package groups part of the system: named groups of external packages. Every rule about
/// package groups is checked here.
/// </summary>
public sealed partial class SoftwareSystem
{
  private const string NoGroupWithIdFormat = "There's no package group with the ID \"{0}\".";
  private const string GroupIdTakenFormat = "Another package group already has the ID \"{0}\".";
  private const string GroupNameTakenFormat = "Another package group is already named \"{0}\".";
  private const string GroupNeedsPackagesReason = "A package group needs at least one package.";
  private const string NoPackageNamedFormat = "There's no external package named \"{0}\".";

  private readonly List<PackageGroup> packageGroups = new List<PackageGroup>();

  /// <summary>
  /// The package groups, in the order they were added.
  /// </summary>
  public IReadOnlyList<PackageGroup> PackageGroups => packageGroups;

  /// <summary>
  /// Adds a package group holding the packages with these names. A name already in another group
  /// leaves that group, which stays even if it's left empty.
  /// </summary>
  /// <param name="id">The group's ID.</param>
  /// <param name="name">The group's name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="packageNames">The names of the packages to put in it.</param>
  /// <param name="home">The map level it's made on; null when it's made off the map.</param>
  /// <exception cref="DomainRuleException">
  /// The name is blank, another group has the ID or name, no package is given, or no external
  /// package has one of the names.
  /// </exception>
  public void AddPackageGroup(
    ItemId id,
    string name,
    string? description,
    IReadOnlyList<string> packageNames,
    MapLevelKey? home)
  {
    RequirePackageGroupIsUnique(null, id, name);
    RequireGroupablePackages(packageNames);

    packageGroups.Add(new PackageGroup(id, name, description, Array.Empty<string>(), home));
    MovePackagesToGroup(packageNames, id, null);
  }

  /// <summary>
  /// Adds an empty package group, as a plan's group entry does before its membership entries put
  /// packages in it.
  /// </summary>
  /// <param name="id">The group's ID.</param>
  /// <param name="name">The group's name.</param>
  /// <param name="description">An optional description.</param>
  /// <exception cref="DomainRuleException">The name is blank, or another group has the ID or name.</exception>
  public void AddPlannedPackageGroup(ItemId id, string name, string? description)
  {
    RequirePackageGroupIsUnique(null, id, name);
    packageGroups.Add(new PackageGroup(id, name, description, Array.Empty<string>(), null));
  }

  /// <summary>
  /// Changes a package group's ID, name and description. Its packages and home stay.
  /// </summary>
  /// <param name="currentId">The group's ID now.</param>
  /// <param name="id">Its new ID; the same as <paramref name="currentId"/> to keep it.</param>
  /// <param name="name">Its new name.</param>
  /// <param name="description">Its new description, or null for none.</param>
  /// <exception cref="DomainRuleException">
  /// There's no group with the current ID, the name is blank, or another group has the ID or name.
  /// </exception>
  public void EditPackageGroup(ItemId currentId, ItemId id, string name, string? description)
  {
    int index = IndexOfPackageGroup(currentId);
    RequirePackageGroupIsUnique(currentId, id, name);

    PackageGroup group = packageGroups[index];
    packageGroups[index] = new PackageGroup(id, name, description, group.PackageNames, group.Home);
    RePointRegionsTo(CodeOwner.ForPackageGroup(currentId), CodeOwner.ForPackageGroup(id));
  }

  /// <summary>
  /// Removes a package group. Its packages stay; they're just in no group now.
  /// </summary>
  /// <param name="id">The group's ID.</param>
  /// <exception cref="DomainRuleException">There's no group with the ID.</exception>
  public void RemovePackageGroup(ItemId id)
  {
    packageGroups.RemoveAt(IndexOfPackageGroup(id));
    DropFromRegions(owner => owner.PackageGroupId == id);
  }

  /// <summary>
  /// Moves the packages with these names into the group with this ID, or out of their groups with
  /// none. Each leaves the group it was in, which stays even if it's left empty.
  /// </summary>
  /// <param name="packageNames">The names of the packages to move.</param>
  /// <param name="groupId">The group to put them in; null to take them out of their groups.</param>
  /// <param name="home">
  /// The map level the move is made on, kept as the home of the group they join and of the groups
  /// they leave; null keeps their homes.
  /// </param>
  /// <exception cref="DomainRuleException">
  /// There's no group with the ID, or no external package has one of the names.
  /// </exception>
  public void MovePackagesToGroup(IReadOnlyList<string> packageNames, ItemId? groupId, MapLevelKey? home)
  {
    int? index = groupId is null ? null : IndexOfPackageGroup(groupId);
    RequirePackagesExist(packageNames);

    if (groupId is not null)
    {
      List<RegionItem> moving = externalPackages
        .Where(package => packageNames.Any(name => ItemName.IsSame(package.Name, name)))
        .Select(package => new RegionItem(CodeOwner.ForPackage(package.Key), null))
        .ToList();
      DropPlacementsBeforeMove(moving, new RegionItem(CodeOwner.ForPackageGroup(groupId), null));
    }

    TakePackagesOutOfGroups(packageNames, home);
    if (index is not int target)
    {
      return;
    }

    PackageGroup group = packageGroups[target];
    List<string> names = WrittenNames(group.PackageNames.Concat(packageNames));
    packageGroups[target] = new PackageGroup(group.Id, group.Name, group.Description, names, home ?? group.Home);
  }

  /// <summary>
  /// Drops from each package group the names no external package has any more, as after a refresh
  /// stops using a package. A group this empties is removed; one that was already empty stays.
  /// </summary>
  public void PrunePackageGroups()
  {
    for (int index = packageGroups.Count - 1; index >= 0; index--)
    {
      PackageGroup group = packageGroups[index];
      List<string> kept = group.PackageNames.Where(HasPackageNamed).ToList();
      if (kept.Count == group.PackageNames.Count)
      {
        continue;
      }

      if (kept.Count == 0)
      {
        packageGroups.RemoveAt(index);
        continue;
      }

      packageGroups[index] = new PackageGroup(group.Id, group.Name, group.Description, kept, group.Home);
    }
  }

  /// <summary>
  /// The group holding the package with this name, or null when it's in none. Capital letters are
  /// ignored.
  /// </summary>
  public PackageGroup? GroupOfPackage(string packageName)
  {
    return packageGroups.FirstOrDefault(group => group.Holds(packageName));
  }

  // A group's home follows a component or build unit that gets a new ID.
  private void RePointGroupHomes(Func<CodeOwner, CodeOwner> newOwnerOf, Func<ItemId, ItemId> newComponentIdOf)
  {
    for (int index = 0; index < packageGroups.Count; index++)
    {
      PackageGroup group = packageGroups[index];
      MapLevelKey? moved = MovedHome(group.Home, newOwnerOf, newComponentIdOf);
      if (moved != group.Home)
      {
        packageGroups[index] = new PackageGroup(group.Id, group.Name, group.Description, group.PackageNames, moved);
      }
    }
  }

  private static MapLevelKey? MovedHome(MapLevelKey? home, Func<CodeOwner, CodeOwner> newOwnerOf, Func<ItemId, ItemId> newComponentIdOf)
  {
    if (home?.Owner is not null)
    {
      return MapLevelKey.ForBox(newOwnerOf(home.Owner), home.Key);
    }

    if (home?.ComponentId is not null)
    {
      return MapLevelKey.ForComponent(newComponentIdOf(home.ComponentId));
    }

    return home;
  }

  // A saved group goes through the same ID and name rules, but may name packages the code no
  // longer uses, or none, so a hand-edited folder still loads.
  private void RestorePackageGroup(PackageGroup group)
  {
    RequirePackageGroupIsUnique(null, group.Id, group.Name);

    TakePackagesOutOfGroups(group.PackageNames, null);

    List<string> names = WrittenNames(group.PackageNames);
    PackageGroup restored = new PackageGroup(group.Id, group.Name, group.Description, names, group.Home);
    packageGroups.Add(restored);
  }

  // A plan entry for a group needs the group; one for a membership needs the package.
  private void RequirePackageGroupItem(PlanItemRef item)
  {
    if (item.Kind == ItemKind.PackageGroup)
    {
      IndexOfPackageGroup(item.Id!);
      return;
    }

    RequirePackagesExist(new[] { item.PackageName! });
  }

  private int IndexOfPackageGroup(ItemId id)
  {
    int index = packageGroups.FindIndex(group => group.Id == id);
    if (index < 0)
    {
      throw new DomainRuleException(string.Format(NoGroupWithIdFormat, id));
    }

    return index;
  }

  // A group's ID and name tell it apart from every other group.
  private void RequirePackageGroupIsUnique(ItemId? ownId, ItemId id, string name)
  {
    IEnumerable<(ItemId Id, string Name)> others = packageGroups.Where(group => group.Id != ownId).Select(group => (group.Id, group.Name));
    RequireIsUnique(others, id, name, GroupIdTakenFormat, GroupNameTakenFormat);
  }

  // At least one name, and each one an external package's.
  private void RequireGroupablePackages(IReadOnlyList<string> packageNames)
  {
    if (packageNames.Count == 0)
    {
      throw new DomainRuleException(GroupNeedsPackagesReason);
    }

    RequirePackagesExist(packageNames);
  }

  private void RequirePackagesExist(IEnumerable<string> packageNames)
  {
    foreach (string packageName in packageNames)
    {
      if (!HasPackageNamed(packageName))
      {
        throw new DomainRuleException(string.Format(NoPackageNamedFormat, packageName));
      }
    }
  }

  private bool HasPackageNamed(string packageName)
  {
    return externalPackages.Any(package => ItemName.IsSame(package.Name, packageName));
  }

  // Each name as the package writes it, once.
  private List<string> WrittenNames(IEnumerable<string> packageNames)
  {
    List<string> names = new List<string>();
    foreach (string packageName in packageNames)
    {
      ExternalPackage? package = externalPackages.FirstOrDefault(candidate => ItemName.IsSame(candidate.Name, packageName));
      string written = package?.Name ?? packageName;
      if (!names.Any(name => ItemName.IsSame(name, written)))
      {
        names.Add(written);
      }
    }

    return names;
  }

  // A name is in at most one group, so joining one leaves the old one. The old group stays.
  private void TakePackagesOutOfGroups(IEnumerable<string> packageNames, MapLevelKey? home)
  {
    List<string> leaving = packageNames.ToList();
    for (int index = 0; index < packageGroups.Count; index++)
    {
      PackageGroup group = packageGroups[index];
      List<string> kept = group.PackageNames
        .Where(name => !leaving.Any(leaver => ItemName.IsSame(leaver, name)))
        .ToList();
      if (kept.Count != group.PackageNames.Count)
      {
        packageGroups[index] = new PackageGroup(group.Id, group.Name, group.Description, kept, home ?? group.Home);
      }
    }
  }
}
