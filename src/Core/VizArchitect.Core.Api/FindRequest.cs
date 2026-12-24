using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// What View → Find asks for: items whose name has the search text in it, from a level.
/// </summary>
/// <param name="Search">Part of the names wanted; a blank search finds nothing.</param>
/// <param name="Scope">The level being looked at: a component's or a code level, or null for the system's level.</param>
/// <param name="SearchesEntireSystem">Whether items outside the level are found too.</param>
/// <param name="Grouping">
/// How build units' code is grouped for where each item found is placed: the window's choice, or the system's starting
/// grouping. Packages are always grouped by namespace.
/// </param>
/// <param name="Kinds">Only items of these kinds are found; null finds every kind.</param>
/// <param name="ShowsRegions">Whether regions are found, and where each item is counts the regions around it.</param>
public sealed record FindRequest(
  string Search,
  CodeScopeRef? Scope,
  bool SearchesEntireSystem,
  CodeGrouping Grouping = CodeGrouping.Namespace,
  IReadOnlyList<ItemKind>? Kinds = null,
  bool ShowsRegions = false);
