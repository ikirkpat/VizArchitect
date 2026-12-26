namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What the <c>region</c> commands that may drop something print.
/// </summary>
/// <param name="Region">The region as it is now.</param>
/// <param name="Dropped">What the change dropped along the way.</param>
public sealed record ChangedRegionOutput(RegionOutput Region, DroppedOutput Dropped);
