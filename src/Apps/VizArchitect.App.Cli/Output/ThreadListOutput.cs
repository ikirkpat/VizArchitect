namespace VizArchitect.App.Cli.Output;

/// <summary>
/// <c>comment list</c>'s result.
/// </summary>
/// <param name="Threads">The threads, oldest first.</param>
public sealed record ThreadListOutput(IReadOnlyList<ThreadSummaryOutput> Threads);
