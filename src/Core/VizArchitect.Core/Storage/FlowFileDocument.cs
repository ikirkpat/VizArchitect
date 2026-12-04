namespace VizArchitect.Core.Storage;

/// <summary>
/// A member's method flow, as its code node in the code file holds it.
/// </summary>
/// <param name="Steps">Its top-level steps, in the order they're written.</param>
public sealed record FlowFileDocument(IReadOnlyList<FlowStepFileDocument>? Steps);
