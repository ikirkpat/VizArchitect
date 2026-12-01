namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One part of a rolled-up line's breakdown: how many of its links follow a pattern, and the
/// patterns those links rolled up from.
/// </summary>
/// <param name="Pattern">The pattern's name.</param>
/// <param name="Count">How many links follow it.</param>
/// <param name="Below">The patterns they rolled up from.</param>
public sealed record BreakdownOutput(string Pattern, int Count, IReadOnlyList<BreakdownOutput> Below);
