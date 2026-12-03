using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A step a plan adds to, or changes in, a member's method flow.
/// </summary>
/// <param name="Member">The member whose code the step is in.</param>
/// <param name="Kind">What kind of step it is: a member use, decision, loop, try block, exit or inner function.</param>
/// <param name="Uses">For a member use, the member it uses; otherwise null.</param>
/// <param name="Text">A decision's or loop's condition, or an exit's keyword; otherwise null.</param>
/// <param name="Name">An inner function's name; otherwise null.</param>
/// <param name="Place">Where it goes; ignored when a step is edited.</param>
public sealed record FlowStepDraft(
  CodeBoxRef Member,
  FlowNodeKind Kind,
  CodeBoxRef? Uses,
  string? Text,
  string? Name,
  FlowPlace Place);
