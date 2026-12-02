using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// A kind of code item picked with <c>--kind</c>.
/// </summary>
/// <param name="Kind">The language-neutral kind.</param>
/// <param name="Label">The planning help's label for it, such as «class».</param>
public sealed record PlanningKindChoice(CodeNodeKind Kind, string Label);
