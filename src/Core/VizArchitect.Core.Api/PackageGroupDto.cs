using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A named group of external packages, by package name.
/// </summary>
/// <param name="Id">The group's ID.</param>
/// <param name="Name">The group's name.</param>
/// <param name="Description">An optional description.</param>
/// <param name="PackageNames">The names of the packages in it, in the order they joined.</param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
public sealed record PackageGroupDto(
  ItemId Id,
  string Name,
  string? Description,
  IReadOnlyList<string> PackageNames,
  PlanStatusDto? PlanStatus = null);
