namespace VizArchitect.Core.Storage;

/// <summary>
/// One member's method flow, as its own file in its build unit's flows folder,
/// <c>flows/&lt;component-id&gt;.&lt;id&gt;/</c>, holds it. It holds only that member's own steps:
/// a member use names the member it uses and never holds that member's flow.
/// </summary>
/// <param name="Member">The key of the member whose flow it is.</param>
/// <param name="Steps">Its top-level steps, in the order they're written.</param>
public sealed record FlowFileDocument(string Member, IReadOnlyList<FlowStepFileDocument>? Steps);
