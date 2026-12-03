namespace VizArchitect.Core.Api;

/// <summary>
/// One member's method flow: a tree starting at the member, every used member expanded into its
/// own flow, with the class boxes that wrap runs of uses and the breadcrumb path down to it.
/// </summary>
/// <param name="Root">The member scoped into, at the top.</param>
/// <param name="ClassBoxes">The class boxes, each wrapping the nodes that name it in <see cref="FlowNodeDto.ClassBoxId"/>.</param>
/// <param name="Path">The way down to the member, as on its code level, ending with the member.</param>
public sealed record MethodFlowDto(
  FlowNodeDto Root,
  IReadOnlyList<FlowClassBoxDto> ClassBoxes,
  IReadOnlyList<CodeCrumbDto> Path);
