using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// The view whose threads a map level shows.
/// </summary>
/// <param name="Scope">The node whose inside is shown; null for the world view.</param>
/// <param name="Grouping">
/// How build units' code is grouped in the view: the window's choice, or the system's starting
/// grouping. Packages are always grouped by namespace.
/// </param>
public readonly record struct ThreadViewRef(PlanItemRef? Scope, CodeGrouping Grouping = CodeGrouping.Namespace);
