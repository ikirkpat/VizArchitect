namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One kind of code item a plan can add to a build unit or package, with its language's labels.
/// </summary>
/// <param name="Kind">The language-neutral kind, in lower case, such as <c>type</c>.</param>
/// <param name="Labels">The labels <c>code add --kind</c> takes for it, such as «class».</param>
/// <param name="Details">The detail fields an item of this kind can have.</param>
public sealed record PlanningKindOutput(string Kind, IReadOnlyList<string> Labels, IReadOnlyList<PlanningDetailOutput> Details);
