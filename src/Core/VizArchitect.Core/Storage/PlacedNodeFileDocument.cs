using System.Text.Json.Serialization;

namespace VizArchitect.Core.Storage;

/// <summary>
/// A node placed in a region, as the region's file holds it. Only the parts its kind needs are written.
/// </summary>
/// <param name="Kind">What kind of node it is.</param>
/// <param name="ComponentId">The component, or the build unit's component.</param>
/// <param name="BuildUnitId">The build unit, or the one holding the code item.</param>
/// <param name="Id">The external system's or package group's ID.</param>
/// <param name="Package">The package's name, for every version of it.</param>
/// <param name="OwnerPackage">The key of the package holding the code item.</param>
/// <param name="CodeKey">The code item's key.</param>
public sealed record PlacedNodeFileDocument(
  PlacedNodeFileKind Kind,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ComponentId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? BuildUnitId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Id = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Package = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerPackage = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CodeKey = null);
