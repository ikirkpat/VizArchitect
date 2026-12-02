namespace VizArchitect.Core.Storage;

/// <summary>
/// A link a plan entry names: its two ends, the points it joins, and its pattern.
/// </summary>
public sealed record PlanLinkFileDocument(
  PlanItemFileDocument Source,
  string SourcePoint,
  PlanItemFileDocument Target,
  string TargetPoint,
  string Pattern);
