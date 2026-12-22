using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// What the system file, <c>&lt;system-id&gt;.vas</c>, holds: the system's details, where its code
/// artifacts are saved, and the links that start at it. A file may hold a <c>codeGrouping</c> field;
/// it's ignored, because each window picks its own grouping. <c>lastRefreshedAt</c> is here only
/// when the code artifacts are in the system folder, and a file with no <c>codeArtifacts</c> (saved
/// before the choice existed) is This system's files.
/// </summary>
public sealed record SystemFileDocument(
  int FormatVersion,
  string Id,
  string Name,
  string? Description,
  string? CodeLocation,
  DateTimeOffset? LastRefreshedAt,
  IReadOnlyList<SystemLinkFileDocument>? Integrations = null,
  CodeArtifactsStorage? CodeArtifacts = null);
