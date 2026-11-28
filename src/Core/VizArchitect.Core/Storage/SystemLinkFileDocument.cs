namespace VizArchitect.Core.Storage;

/// <summary>
/// One link between systems as its source system's file holds it: everything but the source, which
/// is the system the file is for. The target is a system's ID: the open system's or an external
/// system's.
/// </summary>
public sealed record SystemLinkFileDocument(
  string SourcePoint,
  string TargetSystem,
  string TargetPoint,
  string Pattern);
