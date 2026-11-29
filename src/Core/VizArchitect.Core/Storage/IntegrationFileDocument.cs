using System.Text.Json.Serialization;

namespace VizArchitect.Core.Storage;

/// <summary>
/// One link as its source build unit's file holds it: everything but the source, which is the
/// build unit the file is for. A link found in code is marked <c>fromCode</c>, and may point at a
/// build unit in another component.
/// </summary>
public sealed record IntegrationFileDocument(
  string SourcePoint,
  string TargetComponentId,
  string TargetBuildUnitId,
  string TargetPoint,
  string Pattern,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool FromCode = false);
