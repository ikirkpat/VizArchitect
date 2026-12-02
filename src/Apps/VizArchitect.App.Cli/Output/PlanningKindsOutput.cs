namespace VizArchitect.App.Cli.Output;

/// <summary>
/// <c>code kinds</c>' result.
/// </summary>
/// <param name="Kinds">The kinds of code item a plan can add to the build unit or package.</param>
public sealed record PlanningKindsOutput(IReadOnlyList<PlanningKindOutput> Kinds);
