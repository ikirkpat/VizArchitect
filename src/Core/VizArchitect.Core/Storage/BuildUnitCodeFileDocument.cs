namespace VizArchitect.Core.Storage;

/// <summary>
/// What a build unit's code file, <c>code/&lt;component-id&gt;.&lt;id&gt;.json</c>, holds: when its
/// code was last generated, why it couldn't be read the last time it was tried, its public nodes and
/// the links found that start in them, and whether its members' method flows were read (missing,
/// so false, in files saved before flows were).
/// </summary>
public sealed record BuildUnitCodeFileDocument(
  string ComponentId,
  string BuildUnitId,
  DateTimeOffset? LastGeneratedAt,
  string? CodeProblem,
  IReadOnlyList<CodeNodeFileDocument>? Nodes,
  IReadOnlyList<CodeLinkFileDocument>? Links,
  bool HasFlows = false);
