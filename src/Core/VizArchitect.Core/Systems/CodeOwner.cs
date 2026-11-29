using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// What holds a code node: a build unit, by its component's ID and its own ID, or an external
/// package, by its key.
/// </summary>
public sealed record CodeOwner
{
  private CodeOwner(ItemId? componentId, ItemId? buildUnitId, string? packageKey)
  {
    ComponentId = componentId;
    BuildUnitId = buildUnitId;
    PackageKey = packageKey;
  }

  /// <summary>The ID of the build unit's component; null for a package.</summary>
  public ItemId? ComponentId { get; }

  /// <summary>The build unit's ID; null for a package.</summary>
  public ItemId? BuildUnitId { get; }

  /// <summary>The package's key; null for a build unit.</summary>
  public string? PackageKey { get; }

  /// <summary>Whether the owner is a build unit.</summary>
  public bool IsBuildUnit => BuildUnitId is not null;

  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static CodeOwner ForBuildUnit(ItemId componentId, ItemId id) => new CodeOwner(componentId, id, null);

  /// <summary>
  /// The external package with this key.
  /// </summary>
  public static CodeOwner ForPackage(string key) => new CodeOwner(null, null, key);
}
