namespace VizArchitect.Core.Systems.Integrations;

/// <summary>
/// A pair together with the pattern that lists it.
/// </summary>
/// <param name="Pattern">The pattern.</param>
/// <param name="Pair">One of its pairs.</param>
public sealed record PatternPair(IntegrationPattern Pattern, IntegrationPair Pair);
