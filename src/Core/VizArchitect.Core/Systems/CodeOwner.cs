using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// What holds a code node: a build unit, by its component's ID and its own ID, or an external
/// package, by its key. A component, by its ID, names the box a code level shows around build
/// units from outside its scope; a package group, by its ID, names the box around its packages.
/// Neither holds code itself.
/// </summary>
public sealed record CodeOwner
{
  private CodeOwner(ItemId? componentId, ItemId? buildUnitId, string? packageKey, ItemId? packageGroupId)
  {
    ComponentId = componentId;
    BuildUnitId = buildUnitId;
    PackageKey = packageKey;
    PackageGroupId = packageGroupId;
  }

  /// <summary>The ID of the build unit's component, or the component's own; null for a package or group.</summary>
  public ItemId? ComponentId { get; }

  /// <summary>The build unit's ID; null for a package or group.</summary>
  public ItemId? BuildUnitId { get; }

  /// <summary>The package's key; null for a build unit or group.</summary>
  public string? PackageKey { get; }

  /// <summary>The package group's ID; null for anything else.</summary>
  public ItemId? PackageGroupId { get; }

  /// <summary>Whether the owner is a build unit.</summary>
  public bool IsBuildUnit => BuildUnitId is not null;

  /// <summary>Whether it names a component, for the box around build units from outside a scope.</summary>
  public bool IsComponent => ComponentId is not null && BuildUnitId is null;

  /// <summary>Whether it names a package group, for the box around its packages.</summary>
  public bool IsPackageGroup => PackageGroupId is not null;

  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static CodeOwner ForBuildUnit(ItemId componentId, ItemId id) => new CodeOwner(componentId, id, null, null);

  /// <summary>
  /// The external package with this key.
  /// </summary>
  public static CodeOwner ForPackage(string key) => new CodeOwner(null, null, key, null);

  /// <summary>
  /// The component with this ID, for the box a code level shows around its build units.
  /// </summary>
  public static CodeOwner ForComponent(ItemId componentId) => new CodeOwner(componentId, null, null, null);

  /// <summary>
  /// The package group with this ID, for the box a code level shows around its packages.
  /// </summary>
  public static CodeOwner ForPackageGroup(ItemId groupId) => new CodeOwner(null, null, null, groupId);
}
