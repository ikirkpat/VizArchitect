namespace VizArchitect.Core.Api;

/// <summary>
/// Names one step of a member's method flow.
/// </summary>
/// <param name="Member">The member whose code the step is in.</param>
/// <param name="Key">The step's key in that member's flow.</param>
public readonly record struct FlowStepRef(CodeBoxRef Member, string Key);
