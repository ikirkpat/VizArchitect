namespace VizArchitect.Core.Storage;

/// <summary>
/// One branch of a flow step, as the code file holds it.
/// </summary>
/// <param name="Label">The branch's label, or null for a loop's or inner function's body.</param>
/// <param name="Steps">The steps on the branch, in the order they're written.</param>
public sealed record FlowBranchFileDocument(string? Label, IReadOnlyList<FlowStepFileDocument>? Steps);
