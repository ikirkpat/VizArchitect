namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What the <c>region</c> commands that show or change one region print.
/// </summary>
/// <param name="Region">The region as it is now.</param>
public sealed record SingleRegionOutput(RegionOutput Region);
