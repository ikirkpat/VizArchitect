namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One node of a method flow, with the branches below it.
/// </summary>
/// <param name="Path">Where it is in the flow shown, such as <c>0.0.1</c>.</param>
/// <param name="CopyKey">The same for every node that stands for the same thing.</param>
/// <param name="Kind">What kind of node it is, such as <c>member-use</c> or <c>decision</c>.</param>
/// <param name="Name">Its name.</param>
/// <param name="Text">A decision's or loop's condition, or an exit's keyword; left out otherwise.</param>
/// <param name="Uses">The member or type it uses, written as code boxes are; left out on other kinds.</param>
/// <param name="ClassBox">The ID of the class box it sits in; left out when it's in none.</param>
/// <param name="Branches">The branches below it.</param>
/// <param name="LoopsBackTo">The path of the node an arrow back points to; left out otherwise.</param>
/// <param name="IsCollapsed">Whether its branches are hidden.</param>
/// <param name="Code">Where its code is, to open it in an editor; left out with none.</param>
/// <param name="Step">The step's key in its member's flow, as <c>flow edit</c> takes it; left out on nodes that aren't steps.</param>
/// <param name="PlanStatus">Its statuses under the plan the command ran under, in lower case; left out with no plan.</param>
/// <param name="PlanProblem">Why its change in the plan no longer lines up, if it doesn't; left out otherwise.</param>
/// <param name="HasLeftOutNeighbors">Whether a node joined to it was left out; only for a <c>--diffs-only</c> read.</param>
public sealed record FlowNodeOutput(
  string Path,
  string CopyKey,
  string Kind,
  string Name,
  string? Text,
  string? Uses,
  string? ClassBox,
  IReadOnlyList<FlowBranchOutput> Branches,
  string? LoopsBackTo,
  bool IsCollapsed,
  CodeOutput? Code,
  string? Step,
  IReadOnlyList<string>? PlanStatus = null,
  string? PlanProblem = null,
  bool? HasLeftOutNeighbors = null);
