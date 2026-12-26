namespace VizArchitect.Core.Systems;

/// <summary>
/// What removing regions removes with them.
/// </summary>
/// <param name="Nested">The regions nested in them, at any depth.</param>
/// <param name="Connections">The connections touching any of them.</param>
public sealed record RegionRemoval(IReadOnlyList<Region> Nested, IReadOnlyList<Integration> Connections);
