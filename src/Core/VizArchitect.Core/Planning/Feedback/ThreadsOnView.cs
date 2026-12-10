namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// The threads a map view may show: threads on nodes and lines with a target other than the view's
/// own scope (which the view doesn't draw), and the inside threads of its scope, or of the world
/// view. The screen then keeps only the targets it draws.
/// </summary>
public static class ThreadsOnView
{
  /// <summary>
  /// The threads for the view looking into <paramref name="scope"/>, in the order given.
  /// </summary>
  /// <param name="threads">The threads, each with only its found targets.</param>
  /// <param name="scope">What the view looks into; null for the world view.</param>
  public static IReadOnlyList<NoteThread> For(IReadOnlyList<NoteThread> threads, PlanItemRef? scope)
  {
    return threads.Where(thread => IsShownIn(thread.Place, scope)).ToList();
  }

  private static bool IsShownIn(ThreadPlace place, PlanItemRef? scope)
  {
    if (place.IsInsideWorld)
    {
      return scope is null;
    }

    if (place.Inside is PlanItemRef inside)
    {
      return inside == scope;
    }

    return place.Targets.Any(target => target.Item is null || target.Item != scope);
  }
}
