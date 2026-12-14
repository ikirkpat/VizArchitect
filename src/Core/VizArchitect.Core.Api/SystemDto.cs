using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// The open system as it is now: its details, its components (each with its build units), the links
/// between its items, the external systems it talks to, and the groups of its external packages.
/// </summary>
/// <param name="Id">The system's ID.</param>
/// <param name="Name">The system's name.</param>
/// <param name="Description">An optional description.</param>
/// <param name="SharedCodeLocation">
/// The code location shared with the system, as a path relative to its folder, or null.
/// </param>
/// <param name="LastRefreshedAt">When the code was last read, or null if it never has been.</param>
/// <param name="Components">The system's components.</param>
/// <param name="Integrations">The links between the system's items.</param>
/// <param name="ExternalSystems">The systems it talks to, in the order they were added.</param>
/// <param name="ExternalPackages">The packages its code uses, one per name and version.</param>
/// <param name="PackageGroups">The named groups of its external packages, in the order they were added.</param>
/// <param name="StartingGrouping">
/// How a map of the system groups its build units' code when it first opens: its languages' own
/// way when they all agree, and by namespace otherwise.
/// </param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
/// <param name="IsOutsideDiffs">With a plan open, whether Diffs Only would hide its box on the world level.</param>
/// <param name="IsOutsidePrimaryDiffs">With a plan open, whether Diffs Only would hide its box on the world level with Primarily Nodes on.</param>
public sealed record SystemDto(
  ItemId Id,
  string Name,
  string? Description,
  string? SharedCodeLocation,
  DateTimeOffset? LastRefreshedAt,
  IReadOnlyList<ComponentDto> Components,
  IReadOnlyList<IntegrationDto> Integrations,
  IReadOnlyList<ExternalSystemDto> ExternalSystems,
  IReadOnlyList<ExternalPackageDto> ExternalPackages,
  IReadOnlyList<PackageGroupDto> PackageGroups,
  CodeGrouping StartingGrouping,
  PlanStatusDto? PlanStatus = null,
  bool IsOutsideDiffs = false,
  bool IsOutsidePrimaryDiffs = false);
