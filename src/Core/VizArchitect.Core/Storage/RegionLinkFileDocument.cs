namespace VizArchitect.Core.Storage;

/// <summary>
/// One connection between regions as its source region's file holds it: everything but the source,
/// which is the region the file is for.
/// </summary>
public sealed record RegionLinkFileDocument(
  string SourcePoint,
  string TargetRegion,
  string TargetPoint,
  string Pattern);
