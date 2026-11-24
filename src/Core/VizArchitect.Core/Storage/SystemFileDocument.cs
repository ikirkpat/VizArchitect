namespace VizArchitect.Core.Storage;

/// <summary>
/// What <c>system.json</c> holds.
/// </summary>
public sealed record SystemFileDocument(
  int FormatVersion,
  string Id,
  string Name,
  string? Description,
  string? CodeLocation,
  DateTimeOffset? LastRefreshedAt);
