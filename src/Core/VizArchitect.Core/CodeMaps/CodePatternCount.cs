using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// How many of a line's links follow one pattern.
/// </summary>
/// <param name="PatternId">The pattern.</param>
/// <param name="Count">How many of the line's links follow it.</param>
public sealed record CodePatternCount(ItemId PatternId, int Count);
