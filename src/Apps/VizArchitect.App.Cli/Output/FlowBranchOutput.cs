namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One branch below a method flow node: a decision's condition, a loop's body, or the steps of a
/// member.
/// </summary>
/// <param name="Label">What leads into the branch, such as a condition or <c>else</c>; left out with none.</param>
/// <param name="Nodes">The nodes in the branch, in order.</param>
public sealed record FlowBranchOutput(string? Label, IReadOnlyList<FlowNodeOutput> Nodes);
