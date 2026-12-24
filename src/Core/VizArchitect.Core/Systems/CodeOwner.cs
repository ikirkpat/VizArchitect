using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// What holds a code node: a build unit, by its component's ID and its own ID, or an external
/// package, by its key. The others hold no code, and only name a box on the map: a component, by its
/// ID, around build units from outside a code level's scope; a package group around its packages; a
/// region around what's placed in it; and an external system or the open system on the world level.
/// </summary>
public sealed record CodeOwner
{
  private CodeOwner()
  {
  }

  /// <summary>The ID of the build unit's component, or the component's own; null for anything else.</summary>
  public ItemId? ComponentId { get; private init; }

  /// <summary>The build unit's ID; null for anything else.</summary>
  public ItemId? BuildUnitId { get; private init; }

  /// <summary>The package's key; null for anything else.</summary>
  public string? PackageKey { get; private init; }

  /// <summary>The package group's ID; null for anything else.</summary>
  public ItemId? PackageGroupId { get; private init; }

  /// <summary>The region's ID; null for anything else.</summary>
  public ItemId? RegionId { get; private init; }

  /// <summary>The external system's ID; null for anything else.</summary>
  public ItemId? ExternalSystemId { get; private init; }

  /// <summary>The open system's ID; null for anything else.</summary>
  public ItemId? SystemId { get; private init; }

  /// <summary>Whether the owner is a build unit.</summary>
  public bool IsBuildUnit => BuildUnitId is not null;

  /// <summary>Whether it names a component, for the box around build units from outside a scope.</summary>
  public bool IsComponent => ComponentId is not null && BuildUnitId is null;

  /// <summary>Whether it names a package group, for the box around its packages.</summary>
  public bool IsPackageGroup => PackageGroupId is not null;

  /// <summary>Whether it names a region.</summary>
  public bool IsRegion => RegionId is not null;

  /// <summary>Whether it names an external system.</summary>
  public bool IsExternalSystem => ExternalSystemId is not null;

  /// <summary>Whether it names the open system.</summary>
  public bool IsSystem => SystemId is not null;

  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static CodeOwner ForBuildUnit(ItemId componentId, ItemId id) => new CodeOwner { ComponentId = componentId, BuildUnitId = id };

  /// <summary>
  /// The external package with this key.
  /// </summary>
  public static CodeOwner ForPackage(string key) => new CodeOwner { PackageKey = key };

  /// <summary>
  /// The component with this ID, for the box a code level shows around its build units.
  /// </summary>
  public static CodeOwner ForComponent(ItemId componentId) => new CodeOwner { ComponentId = componentId };

  /// <summary>
  /// The package group with this ID, for the box a code level shows around its packages.
  /// </summary>
  public static CodeOwner ForPackageGroup(ItemId groupId) => new CodeOwner { PackageGroupId = groupId };

  /// <summary>
  /// The region with this ID, for the box around what's placed in it.
  /// </summary>
  public static CodeOwner ForRegion(ItemId regionId) => new CodeOwner { RegionId = regionId };

  /// <summary>
  /// The external system with this ID, for its box on the world level.
  /// </summary>
  public static CodeOwner ForExternalSystem(ItemId externalSystemId) => new CodeOwner { ExternalSystemId = externalSystemId };

  /// <summary>
  /// The open system, by its ID, for its box on the world level.
  /// </summary>
  public static CodeOwner ForSystem(ItemId systemId) => new CodeOwner { SystemId = systemId };
}
