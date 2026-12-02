using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One build unit of a component.
/// </summary>
/// <param name="Id">The build unit's ID, unique within its component.</param>
/// <param name="Name">The build unit's name.</param>
/// <param name="Description">An optional description.</param>
/// <param name="CodePath">Where its code is, inside the code location, or null.</param>
/// <param name="ComponentId">The ID of the component it belongs to.</param>
/// <param name="LanguageAdapterId">The language adapter that reads its code, or null.</param>
/// <param name="HasCode">Whether its code has been generated at least once.</param>
/// <param name="LastGeneratedAt">When its code was last generated, or null if it never was.</param>
/// <param name="CodeProblem">Why its code couldn't be read the last time it was tried ("code not found"), or null.</param>
/// <param name="IsMarkedNew">Whether generating added or read it along the way since the system was opened.</param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
public sealed record BuildUnitDto(
  ItemId Id,
  string Name,
  string? Description,
  CodePath? CodePath,
  ItemId ComponentId,
  ItemId? LanguageAdapterId,
  bool HasCode,
  DateTimeOffset? LastGeneratedAt,
  string? CodeProblem,
  bool IsMarkedNew,
  PlanStatusDto? PlanStatus = null);
