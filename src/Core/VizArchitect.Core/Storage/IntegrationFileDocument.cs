namespace VizArchitect.Core.Storage;

/// <summary>
/// One link as its source build unit's file holds it: everything but the source, which is the
/// build unit the file is for.
/// </summary>
public sealed record IntegrationFileDocument(
  string SourcePoint,
  string TargetComponentId,
  string TargetBuildUnitId,
  string TargetPoint,
  string Pattern);
