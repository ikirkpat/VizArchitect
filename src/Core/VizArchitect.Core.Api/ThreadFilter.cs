namespace VizArchitect.Core.Api;

/// <summary>
/// Which of a plan's threads to list.
/// </summary>
/// <param name="On">Only threads on this node or line; null for any.</param>
/// <param name="IsWaitingForAgent">Only threads whose last note isn't an agent's.</param>
public readonly record struct ThreadFilter(NoteTargetRef? On, bool IsWaitingForAgent);
