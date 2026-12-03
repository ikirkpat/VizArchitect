namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>flow show</c> prints: one member's method flow.
/// </summary>
/// <param name="Member">The member the flow starts at, written as code boxes are.</param>
/// <param name="Path">The steps down to the member.</param>
/// <param name="Root">The node for the member, with the flow below it.</param>
/// <param name="ClassBoxes">The boxes for the types whose members the flow uses.</param>
public sealed record FlowOutput(
  string Member,
  IReadOnlyList<CrumbOutput> Path,
  FlowNodeOutput Root,
  IReadOnlyList<FlowClassBoxOutput> ClassBoxes);
