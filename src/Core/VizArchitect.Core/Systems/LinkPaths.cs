namespace VizArchitect.Core.Systems;

/// <summary>
/// Finds a way along links from one item to another, breadth first, so the way found is one of the
/// shortest. Used to refuse a link or a move that would lead back to where it started, and to name
/// the items on that loop.
/// </summary>
public static class LinkPaths
{
  /// <summary>
  /// The items on a shortest way from one item to another, both ends included, or null when the
  /// links never arrive there. From an item to itself, the way is that item alone.
  /// </summary>
  /// <param name="from">Where the way starts.</param>
  /// <param name="to">Where it should arrive.</param>
  /// <param name="next">The items one link away from an item.</param>
  public static IReadOnlyList<T>? Find<T>(T from, T to, Func<T, IEnumerable<T>> next)
    where T : notnull
  {
    Dictionary<T, T> cameFrom = new Dictionary<T, T>();
    HashSet<T> visited = new HashSet<T> { from };
    Queue<T> waiting = new Queue<T>();
    waiting.Enqueue(from);

    while (waiting.Count > 0)
    {
      T current = waiting.Dequeue();
      if (EqualityComparer<T>.Default.Equals(current, to))
      {
        return PathTo(current, from, cameFrom);
      }

      foreach (T neighbor in next(current))
      {
        if (visited.Add(neighbor))
        {
          cameFrom[neighbor] = current;
          waiting.Enqueue(neighbor);
        }
      }
    }

    return null;
  }

  // Walks back from the end to the start, then turns the way around.
  private static IReadOnlyList<T> PathTo<T>(T end, T start, Dictionary<T, T> cameFrom)
    where T : notnull
  {
    List<T> path = new List<T> { end };
    T current = end;
    while (!EqualityComparer<T>.Default.Equals(current, start))
    {
      current = cameFrom[current];
      path.Add(current);
    }

    path.Reverse();
    return path;
  }
}
