namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>code grouping</c> prints.
/// </summary>
/// <param name="CodeGrouping">How code is grouped now: <c>namespace</c> or <c>folder</c>.</param>
public sealed record CodeGroupingOutput(string CodeGrouping);
