namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One integration point.
/// </summary>
/// <param name="Id">Its ID, as <c>link add</c> and <c>link targets</c> take it.</param>
/// <param name="Name">Its name.</param>
public sealed record PointOutput(string Id, string Name);
