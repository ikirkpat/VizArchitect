namespace VizArchitect.Core.Api;

/// <summary>
/// One link between two build units of the open system, or between two systems.
/// </summary>
/// <param name="Link">Which items and points it joins, and its pattern.</param>
/// <param name="PatternName">Its pattern's name, shown as the link's label.</param>
/// <param name="IsFromCode">Whether it was found in code; such a link can't be removed by hand.</param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
public sealed record IntegrationDto(IntegrationRef Link, string PatternName, bool IsFromCode, PlanStatusDto? PlanStatus = null);
