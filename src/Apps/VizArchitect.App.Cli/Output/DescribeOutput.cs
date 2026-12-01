namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>describe</c> prints: every command the app has, and where its reference docs are.
/// </summary>
/// <param name="Commands">Every command, in the order the tree holds them.</param>
/// <param name="Docs">Where the reference docs are.</param>
public sealed record DescribeOutput(IReadOnlyList<CommandOutput> Commands, DocsOutput Docs);
