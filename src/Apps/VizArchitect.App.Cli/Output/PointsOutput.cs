namespace VizArchitect.App.Cli.Output;

/// <summary>
/// The source integration points every item of one kind has.
/// </summary>
/// <param name="ItemKind">The kind of item, such as <c>buildUnit</c>.</param>
/// <param name="SourcePoints">Its source points, in the order they're shown.</param>
public sealed record PointsOutput(string ItemKind, IReadOnlyList<PointOutput> SourcePoints);
