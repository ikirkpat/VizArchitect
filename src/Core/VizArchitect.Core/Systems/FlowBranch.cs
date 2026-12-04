namespace VizArchitect.Core.Systems;

/// <summary>
/// One branch of a flow step: a decision's condition, a try block's path, or the body of a loop or
/// inner function.
/// </summary>
/// <param name="Label">The branch's label, such as its condition or <c>else</c>; null for a loop's or inner function's body.</param>
/// <param name="Steps">The steps on the branch, in the order they're written.</param>
public sealed record FlowBranch(string? Label, IReadOnlyList<FlowStep> Steps);
