namespace VizArchitect.Core.Api;

/// <summary>
/// What a build unit's language offers when planning code in it: the kinds of code item it can
/// hold, each with its labels and detail fields.
/// </summary>
/// <param name="Kinds">The kinds of code item, in the order they're offered.</param>
public sealed record PlanningHelpDto(IReadOnlyList<PlanningKindDto> Kinds);
