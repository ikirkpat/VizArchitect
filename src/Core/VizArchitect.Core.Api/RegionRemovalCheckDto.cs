namespace VizArchitect.Core.Api;

/// <summary>
/// What removing regions would remove with them. Reading it changes nothing.
/// </summary>
/// <param name="NestedRegions">The regions nested in them, at any depth.</param>
/// <param name="Connections">The region connections touching any of them.</param>
public sealed record RegionRemovalCheckDto(IReadOnlyList<RegionDto> NestedRegions, IReadOnlyList<IntegrationDto> Connections);
