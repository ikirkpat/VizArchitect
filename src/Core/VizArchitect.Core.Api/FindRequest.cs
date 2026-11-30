namespace VizArchitect.Core.Api;

/// <summary>
/// What View → Find asks for: items whose name has the search text in it, from a level.
/// </summary>
/// <param name="Search">Part of the names wanted; a blank search finds nothing.</param>
/// <param name="Scope">The level being looked at: a component's or a code level, or null for the system's level.</param>
/// <param name="SearchesEntireSystem">Whether items outside the level are found too.</param>
public sealed record FindRequest(string Search, CodeScopeRef? Scope, bool SearchesEntireSystem);
