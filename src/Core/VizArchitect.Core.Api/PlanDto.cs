using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One plan of the open system: a proposed set of changes, kept apart from the actual state.
/// </summary>
/// <param name="Id">The plan's ID, unique among the plans in its system folder's plans folder.</param>
/// <param name="Title">The plan's title.</param>
/// <param name="Description">An optional description.</param>
/// <param name="Links">Links to related work, such as tickets or documents.</param>
/// <param name="CreatedAt">When it was started.</param>
/// <param name="UpdatedAt">When it was last changed.</param>
/// <param name="Ref">Names the plan by where its file is.</param>
/// <param name="FilePath">
/// The plan file's full path; null for a plan in the plans folder of a system never saved.
/// </param>
/// <param name="IsRecent">
/// Whether it's one of this machine's recent plans for the system, kept outside its plans folder.
/// </param>
public sealed record PlanDto(
  ItemId Id,
  string Title,
  string? Description,
  IReadOnlyList<string> Links,
  DateTimeOffset CreatedAt,
  DateTimeOffset UpdatedAt,
  PlanRef Ref,
  string? FilePath,
  bool IsRecent = false);
