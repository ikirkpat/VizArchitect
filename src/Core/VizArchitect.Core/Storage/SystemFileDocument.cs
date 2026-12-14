namespace VizArchitect.Core.Storage;

/// <summary>
/// What the system file, <c>&lt;system-id&gt;.vas</c>, holds: the system's details and the links that
/// start at it. A file may hold a <c>codeGrouping</c> field; it's ignored, because each window
/// picks its own grouping.
/// </summary>
public sealed record SystemFileDocument(
  int FormatVersion,
  string Id,
  string Name,
  string? Description,
  string? CodeLocation,
  DateTimeOffset? LastRefreshedAt,
  IReadOnlyList<SystemLinkFileDocument>? Integrations = null);
