namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>describe</c> prints: every command the app has, where its reference docs are, and the
/// fields answers carry under a plan.
/// </summary>
/// <param name="Commands">Every command, in the order the tree holds them.</param>
/// <param name="Docs">Where the reference docs are.</param>
/// <param name="PlanFields">The fields any answer can carry when a command runs under a plan.</param>
public sealed record DescribeOutput(IReadOnlyList<CommandOutput> Commands, DocsOutput Docs, IReadOnlyList<FieldOutput> PlanFields);
