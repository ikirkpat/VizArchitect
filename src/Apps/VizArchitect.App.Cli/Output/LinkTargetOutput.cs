namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One item a link being made could end at.
/// </summary>
/// <param name="Item">The item, written as <c>link add</c> takes it.</param>
/// <param name="Pairs">The target points and patterns the link could use; none when it's refused.</param>
/// <param name="RefusedReason">Why the item can't be the target, if it can't.</param>
public sealed record LinkTargetOutput(string Item, IReadOnlyList<LinkPairOutput> Pairs, string? RefusedReason);
