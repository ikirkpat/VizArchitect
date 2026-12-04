namespace VizArchitect.Core.Systems;

/// <summary>
/// What one member's code does, step by step in the order it's written: the members it uses, and
/// its decisions, loops, try blocks, exits and inner functions.
/// </summary>
/// <param name="Steps">Its top-level steps, in the order they're written.</param>
public sealed record MethodFlow(IReadOnlyList<FlowStep> Steps);
