using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A system the open system talks to.
/// </summary>
/// <param name="Id">The external system's ID.</param>
/// <param name="Name">The external system's name.</param>
/// <param name="Description">An optional description.</param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
/// <param name="IsOutsideDiffs">With a plan open, whether Diffs Only would hide its box on the world level.</param>
/// <param name="IsOutsidePrimaryDiffs">With a plan open, whether Diffs Only would hide its box on the world level with Primarily Nodes on.</param>
public sealed record ExternalSystemDto(
  ItemId Id,
  string Name,
  string? Description,
  PlanStatusDto? PlanStatus = null,
  bool IsOutsideDiffs = false,
  bool IsOutsidePrimaryDiffs = false);
