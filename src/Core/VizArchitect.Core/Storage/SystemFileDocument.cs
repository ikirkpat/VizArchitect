namespace VizArchitect.Core.Storage;

/// <summary>
/// What the system file, <c>&lt;system-id&gt;.vas</c>, holds: the system's details and the links that
/// start at it. Files saved while code grouping was saved still have a <c>codeGrouping</c>; it's
/// ignored, as each window now picks its own grouping.
/// </summary>
public sealed record SystemFileDocument(
  int FormatVersion,
  string Id,
  string Name,
  string? Description,
  string? CodeLocation,
  DateTimeOffset? LastRefreshedAt,
  IReadOnlyList<SystemLinkFileDocument>? Integrations = null);
