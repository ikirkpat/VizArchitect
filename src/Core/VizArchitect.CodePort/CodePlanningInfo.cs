namespace VizArchitect.CodePort;

/// <summary>
/// What a language offers when planning code: the kinds of code item it has.
/// </summary>
/// <param name="Kinds">One entry per kind, in the order they're offered.</param>
public sealed record CodePlanningInfo(IReadOnlyList<CodeKindHelp> Kinds);
