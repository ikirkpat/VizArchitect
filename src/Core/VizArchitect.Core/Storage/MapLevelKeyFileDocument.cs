using System.Text.Json.Serialization;

namespace VizArchitect.Core.Storage;

/// <summary>
/// A map level in a file, such as a package group's or region's home, or where a region is arranged. Only the parts the level needs are written.
/// </summary>
/// <param name="IsWorld">True for the world level; left out for the others.</param>
/// <param name="ComponentId">The component, for its level.</param>
/// <param name="OwnerComponentId">The build unit's component, for a level inside a build unit.</param>
/// <param name="OwnerBuildUnitId">The build unit, for a level inside it.</param>
/// <param name="OwnerPackage">The package's key, for a level inside a package.</param>
/// <param name="OwnerPackageGroupId">The package group, for the level inside it.</param>
/// <param name="OwnerRegionId">The region, for the level inside it.</param>
/// <param name="CodeKey">The code node the level shows, inside the build unit or package.</param>
public sealed record MapLevelKeyFileDocument(
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? IsWorld = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ComponentId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerComponentId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerBuildUnitId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerPackage = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerPackageGroupId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerRegionId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CodeKey = null);
