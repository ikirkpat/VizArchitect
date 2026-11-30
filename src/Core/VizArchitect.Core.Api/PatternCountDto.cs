namespace VizArchitect.Core.Api;

/// <summary>
/// How many of a code line's links follow one pattern.
/// </summary>
/// <param name="PatternName">The pattern's name.</param>
/// <param name="Count">How many of the line's links follow it.</param>
public sealed record PatternCountDto(string PatternName, int Count);
