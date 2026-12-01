namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>describe</c> prints: every command the app has.
/// </summary>
/// <param name="Commands">Every command, in the order the tree holds them.</param>
public sealed record DescribeOutput(IReadOnlyList<CommandOutput> Commands);
