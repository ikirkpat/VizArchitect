using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// The open system as it is now: its details, its components (each with its build units), the links
/// between its items, the external systems it talks to, the groups of its external packages, and its regions.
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
/// <param name="Regions">The regions drawn on its map, in the order they were added.</param>
/// <param name="StartingGrouping">
/// How a map of the system groups its build units' code when it first opens: its languages' own
/// way when they all agree, and by namespace otherwise.
/// </param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
/// <param name="DiffMarks">With a plan open, whether Show Only Diffs would hide its box on the world level, for each Primarily Nodes and Show Removed setting.</param>
/// <param name="CodeArtifacts">Where its code artifacts are saved: on this machine only, or in its files.</param>
/// <param name="CodeArtifactsFolder">
/// The folder on this machine its code artifacts are saved in (for a system never saved, the one it
/// would get); null when they're in its files.
/// </param>
/// <param name="HasNoCodeArtifacts">Whether none of its build units has any code read here yet.</param>
/// <param name="ProposedCodeArtifactsFolder">
/// The folder on this machine its code artifacts would be saved in if it were This machine only:
/// <paramref name="CodeArtifactsFolder"/> when it is, otherwise the folder it would get.
/// </param>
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
  IReadOnlyList<RegionDto> Regions,
  CodeGrouping StartingGrouping,
  PlanStatusDto? PlanStatus = null,
  DiffMarksDto DiffMarks = default,
  CodeArtifactsStorage CodeArtifacts = CodeArtifactsStorage.SystemFiles,
  string? CodeArtifactsFolder = null,
  bool HasNoCodeArtifacts = false,
  string? ProposedCodeArtifactsFolder = null);
