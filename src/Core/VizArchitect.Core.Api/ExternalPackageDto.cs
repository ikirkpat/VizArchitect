using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A package the system's code uses but doesn't own, at one version.
/// </summary>
/// <param name="Key">Its key, <c>name@version</c> in lower case.</param>
/// <param name="Name">The package's name.</param>
/// <param name="Version">The package's version.</param>
/// <param name="IsPlatform">Whether it's one of the platform's own libraries.</param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
/// <param name="GroupId">The package group its name is in; null when it's in none.</param>
public sealed record ExternalPackageDto(
  string Key,
  string Name,
  string Version,
  bool IsPlatform,
  PlanStatusDto? PlanStatus = null,
  ItemId? GroupId = null);
