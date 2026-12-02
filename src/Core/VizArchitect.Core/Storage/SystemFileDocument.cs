using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// What the system file, <c>&lt;system-id&gt;.vas</c>, holds: the system's details, how its code is grouped, and the links
/// that start at it. Files saved before code grouping existed have no <c>codeGrouping</c>.
/// </summary>
public sealed record SystemFileDocument(
  int FormatVersion,
  string Id,
  string Name,
  string? Description,
  string? CodeLocation,
  DateTimeOffset? LastRefreshedAt,
  IReadOnlyList<SystemLinkFileDocument>? Integrations = null,
  CodeGrouping CodeGrouping = CodeGrouping.Namespace);
