using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Points at one file in the system folder that a save writes or deletes: the system's, one
/// component's, one build unit's, one build unit's generated code, one external system's, or one
/// external package's.
/// </summary>
public sealed record ItemRef
{
  private ItemRef(
    ItemId? componentId,
    ItemId? buildUnitId,
    ItemId? externalSystemId,
    bool isBuildUnitCode,
    string? packageKey)
  {
    ComponentId = componentId;
    BuildUnitId = buildUnitId;
    ExternalSystemId = externalSystemId;
    IsBuildUnitCode = isBuildUnitCode;
    PackageKey = packageKey;
  }

  /// <summary>
  /// The system itself (its system file, <c>&lt;system-id&gt;.vas</c>).
  /// </summary>
  public static ItemRef TheSystem { get; } = new ItemRef(null, null, null, false, null);

  /// <summary>
  /// The component with this ID (its <c>components/&lt;id&gt;.json</c>).
  /// </summary>
  public static ItemRef ForComponent(ItemId componentId) => new ItemRef(componentId, null, null, false, null);

  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static ItemRef ForBuildUnit(ItemId componentId, ItemId buildUnitId) => new ItemRef(componentId, buildUnitId, null, false, null);

  /// <summary>
  /// The generated code of the build unit with this ID in the component with that ID (its
  /// <c>code/&lt;component-id&gt;.&lt;id&gt;.json</c>).
  /// </summary>
  public static ItemRef ForBuildUnitCode(ItemId componentId, ItemId buildUnitId) => new ItemRef(componentId, buildUnitId, null, true, null);

  /// <summary>
  /// The external system with this ID (its <c>external-systems/&lt;id&gt;.json</c>).
  /// </summary>
  public static ItemRef ForExternalSystem(ItemId externalSystemId) => new ItemRef(null, null, externalSystemId, false, null);

  /// <summary>
  /// The external package with this key (its <c>external-packages/&lt;name&gt;@&lt;version&gt;.json</c>).
  /// </summary>
  public static ItemRef ForExternalPackage(string packageKey) => new ItemRef(null, null, null, false, packageKey);

  /// <summary>
  /// The component's ID, or the build unit's owner component's ID. Null when this points at the
  /// system, an external system or an external package.
  /// </summary>
  public ItemId? ComponentId { get; }

  /// <summary>
  /// The build unit's ID, or null when this doesn't point at a build unit or its code.
  /// </summary>
  public ItemId? BuildUnitId { get; }

  /// <summary>
  /// The external system's ID, or null when this doesn't point at an external system.
  /// </summary>
  public ItemId? ExternalSystemId { get; }

  /// <summary>
  /// The external package's key, or null when this doesn't point at an external package.
  /// </summary>
  public string? PackageKey { get; }

  /// <summary>
  /// Whether this points at a build unit's generated code rather than the build unit itself.
  /// </summary>
  public bool IsBuildUnitCode { get; }

  /// <summary>
  /// Whether this points at the system's own file.
  /// </summary>
  public bool IsSystem => ComponentId is null && ExternalSystemId is null && PackageKey is null;

  /// <summary>
  /// Whether this points at a build unit's own file.
  /// </summary>
  public bool IsBuildUnit => BuildUnitId is not null && !IsBuildUnitCode;

  /// <summary>
  /// Whether this points at an external system.
  /// </summary>
  public bool IsExternalSystem => ExternalSystemId is not null;

  /// <summary>
  /// Whether this points at an external package.
  /// </summary>
  public bool IsExternalPackage => PackageKey is not null;
}
