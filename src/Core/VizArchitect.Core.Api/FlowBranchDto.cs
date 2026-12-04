namespace VizArchitect.Core.Api;

/// <summary>
/// One branch below a flow node.
/// </summary>
/// <param name="Label">The label on its lines, such as a condition, <c>else</c> or <c>catch (IOException)</c>; null when unlabeled.</param>
/// <param name="Nodes">The nodes on it, left to right in the order the code is written.</param>
public sealed record FlowBranchDto(string? Label, IReadOnlyList<FlowNodeDto> Nodes);
