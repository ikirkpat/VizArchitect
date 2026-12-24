using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Names what holds a code node: a build unit, or an external package by its key. A component, by
/// its ID, names the box a code level shows around build units from outside its scope; a package
/// group, by its ID, names the box around its packages, and a region the box around what's placed in
/// it. An external system and the open system name their boxes on the world level.
/// </summary>
/// <param name="BuildUnit">The build unit holding it; null for a package, a component or a group.</param>
/// <param name="PackageKey">The package's key (<c>name@version</c>); null for anything else.</param>
/// <param name="ComponentId">The component's ID, for a component's box; null otherwise.</param>
/// <param name="PackageGroupId">The package group's ID, for a group's box; null otherwise.</param>
/// <param name="RegionId">The region's ID, for a region's box; null otherwise.</param>
/// <param name="ExternalSystemId">The external system's ID, for its box; null otherwise.</param>
/// <param name="SystemId">The open system's ID, for its box; null otherwise.</param>
public readonly record struct CodeOwnerRef(
  BuildUnitRef? BuildUnit,
  string? PackageKey,
  ItemId? ComponentId = null,
  ItemId? PackageGroupId = null,
  ItemId? RegionId = null,
  ItemId? ExternalSystemId = null,
  ItemId? SystemId = null)
{
  /// <summary>
  /// The component with this ID, for the box around its build units on a code level.
  /// </summary>
  public static CodeOwnerRef ForComponent(ItemId componentId) => new CodeOwnerRef(null, null, componentId);

  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static CodeOwnerRef ForBuildUnit(ItemId componentId, ItemId id)
  {
    BuildUnitRef buildUnit = new BuildUnitRef(componentId, id);
    return new CodeOwnerRef(buildUnit, null);
  }

  /// <summary>
  /// The external package with this key.
  /// </summary>
  public static CodeOwnerRef ForPackage(string key) => new CodeOwnerRef(null, key);

  /// <summary>
  /// The package group with this ID, for the box around its packages.
  /// </summary>
  public static CodeOwnerRef ForPackageGroup(ItemId groupId) => new CodeOwnerRef(null, null, null, groupId);

  /// <summary>
  /// The region with this ID, for the box around what's placed in it.
  /// </summary>
  public static CodeOwnerRef ForRegion(ItemId regionId) => new CodeOwnerRef(null, null, RegionId: regionId);

  /// <summary>
  /// The external system with this ID, for its box on the world level.
  /// </summary>
  public static CodeOwnerRef ForExternalSystem(ItemId externalSystemId) => new CodeOwnerRef(null, null, ExternalSystemId: externalSystemId);

  /// <summary>
  /// The open system, by its ID, for its box on the world level.
  /// </summary>
  public static CodeOwnerRef ForSystem(ItemId systemId) => new CodeOwnerRef(null, null, SystemId: systemId);
}
