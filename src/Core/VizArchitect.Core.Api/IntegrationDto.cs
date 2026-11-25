namespace VizArchitect.Core.Api;

/// <summary>
/// One link between two build units of the open system.
/// </summary>
/// <param name="Link">Which build units and points it joins, and its pattern.</param>
/// <param name="PatternName">Its pattern's name, shown as the link's label.</param>
public sealed record IntegrationDto(IntegrationRef Link, string PatternName);
