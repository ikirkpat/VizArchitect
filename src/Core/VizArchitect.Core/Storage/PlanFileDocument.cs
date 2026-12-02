namespace VizArchitect.Core.Storage;

/// <summary>
/// What a plan's file, <c>plans/&lt;id&gt;.vap</c>, holds: the plan's details, the path of its
/// system's file from the plan file (such as <c>../shop.vas</c>), and one entry per item it changes.
/// </summary>
public sealed record PlanFileDocument(
  string Id,
  string? SystemFile,
  string Title,
  string? Description,
  IReadOnlyList<string>? Links,
  DateTimeOffset CreatedAt,
  DateTimeOffset UpdatedAt,
  IReadOnlyList<PlanEntryFileDocument>? Entries);
