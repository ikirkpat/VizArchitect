namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// Picks the threads a list shows: those on one node or line, those waiting for an agent (whose
/// last note isn't an agent's), or both; oldest comment first.
/// </summary>
public static class ThreadFilters
{
  /// <summary>
  /// The threads that match, oldest comment first.
  /// </summary>
  /// <param name="threads">The threads to pick from, each with only its found targets.</param>
  /// <param name="on">Only threads on this node or line; null for any.</param>
  /// <param name="isWaitingForAgent">Only threads whose last note isn't an agent's.</param>
  public static IReadOnlyList<NoteThread> Match(IReadOnlyList<NoteThread> threads, NoteTarget? on, bool isWaitingForAgent)
  {
    return threads
      .Where(thread => on is null || thread.Place.Targets.Contains(on))
      .Where(thread => !isWaitingForAgent || !thread.LastNote.Author.IsAgent)
      .OrderBy(thread => thread.Comment.WrittenAt)
      .ToList();
  }
}
