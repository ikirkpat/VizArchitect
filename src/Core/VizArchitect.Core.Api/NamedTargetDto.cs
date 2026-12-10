namespace VizArchitect.Core.Api;

/// <summary>
/// One node or line a comment is on, with the names to show it by.
/// </summary>
/// <param name="Target">The node or line.</param>
/// <param name="Name">The node's name as the plan shows it, or a line's from end's name.</param>
/// <param name="ToName">A line's to end's name; null for a node.</param>
public readonly record struct NamedTargetDto(NoteTargetRef Target, string Name, string? ToName);
