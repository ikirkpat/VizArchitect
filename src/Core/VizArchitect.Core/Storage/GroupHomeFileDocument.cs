using System.Text.Json.Serialization;

namespace VizArchitect.Core.Storage;

/// <summary>
/// A package group's home level in its file. Only the parts the level needs are written.
/// </summary>
/// <param name="ComponentId">The component, for its level.</param>
/// <param name="OwnerComponentId">The build unit's component, for a level inside a build unit.</param>
/// <param name="OwnerBuildUnitId">The build unit, for a level inside it.</param>
/// <param name="OwnerPackage">The package's key, for a level inside a package.</param>
/// <param name="CodeKey">The code node the level shows, inside the build unit or package.</param>
public sealed record GroupHomeFileDocument(
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ComponentId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerComponentId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerBuildUnitId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerPackage = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CodeKey = null);
