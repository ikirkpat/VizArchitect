namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>patterns list</c> prints.
/// </summary>
/// <param name="Patterns">The built-in integration patterns, in catalog order.</param>
/// <param name="Points">The source points on each kind of item that has any.</param>
public sealed record PatternsOutput(IReadOnlyList<PatternOutput> Patterns, IReadOnlyList<PointsOutput> Points);
