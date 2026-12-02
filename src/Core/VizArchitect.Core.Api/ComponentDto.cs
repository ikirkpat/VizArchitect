using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One component of the open system.
/// </summary>
/// <param name="Id">The component's ID, unique within its system.</param>
/// <param name="Name">The component's name.</param>
/// <param name="Description">An optional description.</param>
/// <param name="BuildUnits">The component's build units.</param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
public sealed record ComponentDto(
  ItemId Id,
  string Name,
  string? Description,
  IReadOnlyList<BuildUnitDto> BuildUnits,
  PlanStatusDto? PlanStatus = null);
