using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A named group of external packages, by package name, so every version of a package is in it.
/// It's drawn as one box that the lines into its packages roll up to.
/// </summary>
public sealed class PackageGroup
{
  /// <summary>
  /// Creates a package group.
  /// </summary>
  /// <param name="id">The group's ID.</param>
  /// <param name="name">The group's name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="packageNames">The names of the packages in the group, as written.</param>
  /// <param name="home">The map level it was last changed on; null when it has none.</param>
  public PackageGroup(ItemId id, string name, string? description, IReadOnlyList<string> packageNames, MapLevelKey? home)
  {
    Id = id;
    Name = name;
    Description = description;
    PackageNames = packageNames;
    Home = home;
  }

  /// <summary>The group's ID.</summary>
  public ItemId Id { get; }

  /// <summary>The group's name.</summary>
  public string Name { get; }

  /// <summary>An optional description.</summary>
  public string? Description { get; }

  /// <summary>The names of the packages in the group, as written, in the order they joined.</summary>
  public IReadOnlyList<string> PackageNames { get; }

  /// <summary>The map level it was last changed on, where it's drawn when empty; null when it has none.</summary>
  public MapLevelKey? Home { get; }

  /// <summary>Whether the package with this name is in the group. Capital letters are ignored.</summary>
  public bool Holds(string packageName)
  {
    return PackageNames.Any(name => ItemName.IsSame(name, packageName));
  }
}
