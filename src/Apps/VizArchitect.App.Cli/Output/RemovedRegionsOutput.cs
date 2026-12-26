namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>region remove</c> prints.
/// </summary>
/// <param name="RemovedRegions">The IDs of the regions removed: the one asked for, then those nested in it.</param>
/// <param name="RemovedLinks">The connections removed with them.</param>
public sealed record RemovedRegionsOutput(IReadOnlyList<string> RemovedRegions, IReadOnlyList<LinkOutput> RemovedLinks);
