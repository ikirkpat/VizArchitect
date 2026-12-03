namespace VizArchitect.Core.Api;

/// <summary>
/// Where a planned step goes in its member's flow.
/// </summary>
/// <param name="Parent">The key of the step whose branch it goes in, or null for the member's own steps.</param>
/// <param name="Branch">The index of the parent's branch it goes in; 0 for the member's own steps.</param>
/// <param name="After">The key of the step it comes right after, or null to go first.</param>
public readonly record struct FlowPlace(string? Parent, int Branch, string? After);
