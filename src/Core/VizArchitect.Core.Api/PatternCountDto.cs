namespace VizArchitect.Core.Api;

/// <summary>
/// How many of a code line's links follow one pattern: their own pattern, or, on a line their
/// patterns roll up through, the pattern just below the line's, with their own patterns under it.
/// </summary>
/// <param name="PatternName">The pattern's name.</param>
/// <param name="Count">How many of the line's links follow it.</param>
public sealed record PatternCountDto(string PatternName, int Count)
{
  /// <summary>
  /// Creates a count with the counts of the links' own patterns under it.
  /// </summary>
  public PatternCountDto(string patternName, int count, IReadOnlyList<PatternCountDto> parts)
    : this(patternName, count)
  {
    Parts = parts;
  }

  /// <summary>
  /// How many of these links follow each of their own patterns, when they rolled up through this
  /// one; empty when this is the links' own pattern.
  /// </summary>
  public IReadOnlyList<PatternCountDto> Parts { get; init; } = Array.Empty<PatternCountDto>();
}
