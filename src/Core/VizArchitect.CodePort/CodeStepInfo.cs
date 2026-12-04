using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort;

/// <summary>
/// One step of a member's code. A member use names the member it uses; a decision, loop, try block
/// or inner function holds the steps inside it in its branches; an exit holds nothing.
/// </summary>
/// <param name="Key">The step's key, made by the adapter from its place in the member's code, so the same code gives the same key.</param>
/// <param name="Kind">What kind of step it is.</param>
/// <param name="Target">For a member use, the member it uses and where that member is; otherwise null.</param>
/// <param name="Text">A decision's or loop's condition as written, or an exit's keyword; otherwise null.</param>
/// <param name="Name">An inner function's name, such as <c>Place › lambda 1</c>; otherwise null.</param>
/// <param name="Line">The 1-based line where the step is written.</param>
/// <param name="Branches">The steps inside it, one list per branch; empty for a member use or an exit.</param>
public sealed record CodeStepInfo(
  string Key,
  FlowNodeKind Kind,
  CodeTargetInfo? Target,
  string? Text,
  string? Name,
  int Line,
  IReadOnlyList<CodeBranchInfo> Branches);
