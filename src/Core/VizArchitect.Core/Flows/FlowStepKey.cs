using VizArchitect.Core.CodeMaps;

namespace VizArchitect.Core.Flows;

/// <summary>
/// Names one step of a member's method flow.
/// </summary>
/// <param name="Member">The member whose flow it's in.</param>
/// <param name="Key">The step's key in that flow.</param>
public sealed record FlowStepKey(CodeBoxKey Member, string Key);
