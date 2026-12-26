namespace VizArchitect.Core.Api;

/// <summary>
/// A region's arrangement on one map level it was arranged on, or, for a sub-region, was added on.
/// </summary>
/// <param name="Level">The map level.</param>
/// <param name="Arrangement">How it's arranged there.</param>
/// <param name="Order">A sub-region's place among its parent's, from 1; null for any other region.</param>
public sealed record RegionPlacementOnLevelDto(CodeScopeRef Level, RegionArrangementDto Arrangement, int? Order);
