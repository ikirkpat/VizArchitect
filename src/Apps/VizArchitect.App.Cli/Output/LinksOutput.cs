namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>link list</c> prints.
/// </summary>
/// <param name="Links">The saved links.</param>
public sealed record LinksOutput(IReadOnlyList<LinkOutput> Links);
