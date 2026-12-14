using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One node of a method flow: the member at the top, or a step of a member's code (a member use,
/// decision, loop, try block, exit, inner function, or an arrow back to a member further up).
/// </summary>
/// <param name="Path">Where it is in this tree, unique in the flow; what the screen sends back to collapse it.</param>
/// <param name="CopyKey">What it stands for; every copy of the same member, type or step has the same key.</param>
/// <param name="Kind">What kind of node it is.</param>
/// <param name="Name">The name shown: a member's name, an inner function's name, or the step's text.</param>
/// <param name="Text">A decision's or loop's condition as written, or an exit's keyword; otherwise null.</param>
/// <param name="Box">For the top, a member use or an arrow back, the member it stands for; otherwise null.</param>
/// <param name="ClassBoxId">The class box it sits in, or null when it has none.</param>
/// <param name="Branches">The nodes below it, one list per branch; empty for a leaf or a collapsed node.</param>
/// <param name="LoopsBackTo">For an arrow back, the path of the earlier node it points to; otherwise null.</param>
/// <param name="IsCollapsed">Whether it's closed: the screen collapsed it, so its branches are left out, or it's a used member whose own flow isn't open yet, so only the inner functions passed to it show.</param>
/// <param name="CanCollapse">Whether it has anything below it to collapse.</param>
/// <param name="Spot">Where its code is on this machine, or why it can't be opened; null when it has none (a planned step).</param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
/// <param name="Step">The step it is in its member's flow, for a plan to change; null for the top and for nodes that aren't steps of their own member's code.</param>
/// <param name="StepKind">For a step, the kind a plan edits it as, which can differ from <paramref name="Kind"/>: a member use drawn as a decision over implementations or as an arrow back; null for nodes that aren't steps.</param>
/// <param name="IsOutsideDiffs">With a plan open, whether Diffs Only would hide it.</param>
/// <param name="HasLeftOutNeighbors">In a diffs-only read, whether a line joins it to a node that was left out.</param>
/// <param name="IsOutsidePrimaryDiffs">With a plan open, whether Diffs Only would hide it with Primarily Nodes on.</param>
public sealed record FlowNodeDto(
  string Path,
  string CopyKey,
  FlowNodeKind Kind,
  string Name,
  string? Text,
  CodeBoxRef? Box,
  string? ClassBoxId,
  IReadOnlyList<FlowBranchDto> Branches,
  string? LoopsBackTo,
  bool IsCollapsed,
  bool CanCollapse,
  CodeSpotDto? Spot,
  PlanStatusDto? PlanStatus,
  FlowStepRef? Step,
  FlowNodeKind? StepKind = null,
  bool IsOutsideDiffs = false,
  bool HasLeftOutNeighbors = false,
  bool IsOutsidePrimaryDiffs = false);
