namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>link targets</c> prints.
/// </summary>
/// <param name="Targets">Every item the link could end at, and whether it can.</param>
public sealed record LinkTargetsOutput(IReadOnlyList<LinkTargetOutput> Targets);
