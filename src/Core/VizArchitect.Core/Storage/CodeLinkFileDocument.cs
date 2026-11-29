using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// One link found in code, as its source build unit's code file holds it. The source is a node of
/// that build unit; the target is a node of a build unit (by component and build unit ID) or of an
/// external package (by its key).
/// </summary>
public sealed record CodeLinkFileDocument(
  string Source,
  ItemKind SourceKind,
  string SourcePoint,
  string? TargetComponentId,
  string? TargetBuildUnitId,
  string? TargetPackage,
  string Target,
  ItemKind TargetKind,
  string TargetPoint,
  string Pattern);
