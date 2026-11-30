using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// How many of a line's links follow one pattern: their own pattern, or, on a line their patterns
/// roll up through, the pattern just below the line's, with their own patterns under it.
/// </summary>
/// <param name="PatternId">The pattern.</param>
/// <param name="Count">How many of the line's links follow it.</param>
public sealed record CodePatternCount(ItemId PatternId, int Count)
{
  /// <summary>
  /// Creates a count with the counts of the links' own patterns under it.
  /// </summary>
  public CodePatternCount(ItemId patternId, int count, IReadOnlyList<CodePatternCount> parts)
    : this(patternId, count)
  {
    Parts = parts;
  }

  /// <summary>
  /// How many of these links follow each of their own patterns, when they rolled up through this
  /// one; empty when this is the links' own pattern.
  /// </summary>
  public IReadOnlyList<CodePatternCount> Parts { get; init; } = Array.Empty<CodePatternCount>();
}
