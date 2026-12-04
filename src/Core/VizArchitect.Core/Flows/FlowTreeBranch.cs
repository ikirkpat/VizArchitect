namespace VizArchitect.Core.Flows;

/// <summary>
/// One branch below a method flow node.
/// </summary>
/// <param name="Label">The branch's label, such as a condition, <c>else</c>, a catch or an implementing type; null when unlabeled.</param>
/// <param name="Nodes">The nodes on the branch, in order.</param>
public sealed record FlowTreeBranch(string? Label, IReadOnlyList<FlowTreeNode> Nodes);
