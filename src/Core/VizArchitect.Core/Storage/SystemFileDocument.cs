namespace VizArchitect.Core.Storage;

/// <summary>
/// What <c>system.json</c> holds: the system's details and the links that start at it.
/// </summary>
public sealed record SystemFileDocument(
  int FormatVersion,
  string Id,
  string Name,
  string? Description,
  string? CodeLocation,
  DateTimeOffset? LastRefreshedAt,
  IReadOnlyList<SystemLinkFileDocument>? Integrations = null);
