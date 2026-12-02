using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One plan of the open system: a proposed set of changes, kept apart from the actual state.
/// </summary>
/// <param name="Id">The plan's ID, unique within its system; its file is named after it.</param>
/// <param name="Title">The plan's title.</param>
/// <param name="Description">An optional description.</param>
/// <param name="Links">Links to related work, such as tickets or documents.</param>
/// <param name="CreatedAt">When it was started.</param>
/// <param name="UpdatedAt">When it was last changed.</param>
public sealed record PlanDto(
  ItemId Id,
  string Title,
  string? Description,
  IReadOnlyList<string> Links,
  DateTimeOffset CreatedAt,
  DateTimeOffset UpdatedAt);
