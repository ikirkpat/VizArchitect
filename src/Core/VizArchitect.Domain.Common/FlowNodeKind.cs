namespace VizArchitect.Domain.Common;

/// <summary>
/// The language-neutral kind of a node in a method flow: one step of a member's code, or the member
/// a flow starts at.
/// </summary>
public enum FlowNodeKind
{
  /// <summary>One spot where the code uses a member: a call, an object made, or a read or write.</summary>
  MemberUse,

  /// <summary>A whole <c>if … else if … else</c> chain or its like, with a branch per condition.</summary>
  Decision,

  /// <summary>A part of the code that repeats, holding the steps inside it.</summary>
  Loop,

  /// <summary>A <c>try … catch … finally</c>, with the normal path, each catch and the finally as branches.</summary>
  TryBlock,

  /// <summary>A spot where the code leaves early: a return, throw or break.</summary>
  Exit,

  /// <summary>A lambda, local function or query expression, holding its own steps.</summary>
  InnerFunction,

  /// <summary>The member a method flow starts at. Never a step of the code.</summary>
  Method,

  /// <summary>A use of a member already further up the same path, drawn as an arrow back to it. Never a step of the code.</summary>
  ArrowBack,
}
