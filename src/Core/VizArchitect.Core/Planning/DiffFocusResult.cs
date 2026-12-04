namespace VizArchitect.Core.Planning;

/// <summary>
/// Which boxes Diffs Only hides on one level of the map: the ones outside the open plan's diffs,
/// and, of the boxes it keeps, the ones a line joins to a hidden one.
/// </summary>
/// <typeparam name="TKey">What names a box on the level.</typeparam>
/// <param name="Outside">The boxes Diffs Only hides.</param>
/// <param name="WithLeftOutNeighbors">The boxes it keeps that a line joins to a box it hides.</param>
public sealed record DiffFocusResult<TKey>(
  IReadOnlySet<TKey> Outside,
  IReadOnlySet<TKey> WithLeftOutNeighbors)
  where TKey : notnull
{
  /// <summary>Whether Diffs Only hides this box.</summary>
  public bool IsOutside(TKey key) => Outside.Contains(key);

  /// <summary>Whether this box is kept and a line joins it to a box Diffs Only hides.</summary>
  public bool HasLeftOutNeighbors(TKey key) => WithLeftOutNeighbors.Contains(key);
}
