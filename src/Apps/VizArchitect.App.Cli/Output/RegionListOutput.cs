namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>region list</c> prints.
/// </summary>
/// <param name="Regions">Every region, in the order they were added.</param>
public sealed record RegionListOutput(IReadOnlyList<RegionOutput> Regions);
