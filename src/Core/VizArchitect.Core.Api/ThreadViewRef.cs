namespace VizArchitect.Core.Api;

/// <summary>
/// The view whose threads a map level shows.
/// </summary>
/// <param name="Scope">The node whose inside is shown; null for the world view.</param>
public readonly record struct ThreadViewRef(PlanItemRef? Scope);
