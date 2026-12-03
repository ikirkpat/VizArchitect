namespace VizArchitect.Core.Flows;

/// <summary>
/// A member's method flow, worked out for drawing: the tree starting at the member, and the class
/// boxes that wrap runs of its nodes.
/// </summary>
/// <param name="Root">The member scoped into, at the top.</param>
/// <param name="ClassBoxes">The class boxes, each named by the nodes it wraps.</param>
public sealed record MethodFlowTree(FlowTreeNode Root, IReadOnlyList<FlowClassBox> ClassBoxes);
