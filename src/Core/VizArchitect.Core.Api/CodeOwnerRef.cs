using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Names what holds a code node: a build unit, or an external package by its key.
/// </summary>
/// <param name="BuildUnit">The build unit holding it; null for a package.</param>
/// <param name="PackageKey">The package's key (<c>name@version</c>); null for a build unit.</param>
public readonly record struct CodeOwnerRef(BuildUnitRef? BuildUnit, string? PackageKey)
{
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
}
