namespace VizArchitect.Core.Api;

/// <summary>
/// Whether one build unit can be the target of a link being drawn. Exactly one of the two is set.
/// </summary>
/// <param name="Pair">The pair it would be linked through, when it can be the target.</param>
/// <param name="RefusedReason">Why it can't be the target, written for the user.</param>
public readonly record struct LinkTargetDto(LinkPairDto? Pair, string? RefusedReason);
