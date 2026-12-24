using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Names a node placed in a region: a component, build unit, external system, package group or code
/// item, or an external package by its name, so every version of the package is placed with it.
/// </summary>
public sealed record PlacedNode
{
  private PlacedNode(CodeOwner? owner, CodeKey? key, string? packageName)
  {
    Owner = owner;
    Key = key;
    PackageName = packageName;
  }

  /// <summary>The item, or what holds the code item; null for a package.</summary>
  public CodeOwner? Owner { get; }

  /// <summary>The code item's key in <see cref="Owner"/>; null for anything else.</summary>
  public CodeKey? Key { get; }

  /// <summary>The package's name, as written; null for anything else.</summary>
  public string? PackageName { get; }

  /// <summary>The component with this ID.</summary>
  public static PlacedNode ForComponent(ItemId id) => new PlacedNode(CodeOwner.ForComponent(id), null, null);

  /// <summary>The build unit with this ID in the component with that ID.</summary>
  public static PlacedNode ForBuildUnit(ItemId componentId, ItemId id) => new PlacedNode(CodeOwner.ForBuildUnit(componentId, id), null, null);

  /// <summary>The external system with this ID.</summary>
  public static PlacedNode ForExternalSystem(ItemId id) => new PlacedNode(CodeOwner.ForExternalSystem(id), null, null);

  /// <summary>Every version of the external package with this name.</summary>
  public static PlacedNode ForPackage(string name) => new PlacedNode(null, null, name);

  /// <summary>The package group with this ID.</summary>
  public static PlacedNode ForPackageGroup(ItemId id) => new PlacedNode(CodeOwner.ForPackageGroup(id), null, null);

  /// <summary>The code item with this key, held by this build unit or package.</summary>
  public static PlacedNode ForCode(CodeOwner owner, CodeKey key) => new PlacedNode(owner, key, null);

  /// <summary>Whether both name the same node. Capital letters in a package's name are ignored.</summary>
  public bool Equals(PlacedNode? other)
  {
    return other is not null
      && Owner == other.Owner
      && Key == other.Key
      && string.Equals(PackageName, other.PackageName, StringComparison.OrdinalIgnoreCase);
  }

  /// <inheritdoc />
  public override int GetHashCode()
  {
    int nameHash = PackageName is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(PackageName);

    return HashCode.Combine(Owner, Key, nameHash);
  }
}
