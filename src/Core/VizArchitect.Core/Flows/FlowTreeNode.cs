using VizArchitect.Core.CodeMaps;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Flows;

/// <summary>
/// One node of a method flow tree: the member at the top, or a step of a member's code.
/// </summary>
/// <param name="Path">Where it is in this tree, unique in the flow.</param>
/// <param name="CopyKey">What it stands for; every copy of the same member or step has the same key.</param>
/// <param name="Kind">What kind of node it is.</param>
/// <param name="Name">The name shown: a member's name, an inner function's name, or the step's text.</param>
/// <param name="Text">A decision's or loop's condition, or an exit's keyword; otherwise null.</param>
/// <param name="Box">For the top, a member use, an arrow back or a decision over implementations, the member it stands for; otherwise null.</param>
/// <param name="Branches">The nodes below it, one list per branch; empty for a leaf or a collapsed node.</param>
/// <param name="Step">The step it is in its member's flow; null for the top and for nodes that aren't steps.</param>
/// <param name="Line">The 1-based line its step is written on, or 0 when there's none.</param>
public sealed record FlowTreeNode(
  string Path,
  string CopyKey,
  FlowNodeKind Kind,
  string Name,
  string? Text,
  CodeBoxKey? Box,
  IReadOnlyList<FlowTreeBranch> Branches,
  FlowStepKey? Step,
  int Line)
{
  /// <summary>The class box it sits in, or null when it has none.</summary>
  public string? ClassBoxId { get; init; }

  /// <summary>For an arrow back, the path of the earlier node it points to; otherwise null.</summary>
  public string? LoopsBackTo { get; init; }

  /// <summary>
  /// Whether it's closed: the screen collapsed it, so its branches are left out, or it's a used
  /// member whose own flow isn't open, so only the inner functions passed to it are below it.
  /// </summary>
  public bool IsCollapsed { get; init; }

  /// <summary>Whether it has anything below it to collapse.</summary>
  public bool CanCollapse { get; init; }

  /// <summary>
  /// For a step, the kind it has in its member's code, which a plan edits it as: a member use
  /// drawn as a decision over implementations or as an arrow back is still a member use. Null for
  /// nodes that aren't steps.
  /// </summary>
  public FlowNodeKind? StepKind { get; init; }
}
