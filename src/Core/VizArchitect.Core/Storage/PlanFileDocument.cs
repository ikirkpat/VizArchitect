namespace VizArchitect.Core.Storage;

/// <summary>
/// What a plan's file, <c>plans/&lt;id&gt;.json</c>, holds: the plan's details and one entry per
/// item it changes.
/// </summary>
public sealed record PlanFileDocument(
  string Id,
  string Title,
  string? Description,
  IReadOnlyList<string>? Links,
  DateTimeOffset CreatedAt,
  DateTimeOffset UpdatedAt,
  IReadOnlyList<PlanEntryFileDocument>? Entries);
