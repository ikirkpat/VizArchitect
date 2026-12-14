namespace VizArchitect.Core.Planning;

/// <summary>
/// Which boxes Diffs Only hides on one level of the map: the ones outside the open plan's diffs,
/// the ones outside them with Primarily Nodes on, and, of the boxes it keeps, the ones a line joins
/// to a hidden one.
/// </summary>
/// <typeparam name="TKey">What names a box on the level.</typeparam>
/// <param name="Outside">The boxes Diffs Only hides.</param>
/// <param name="OutsidePrimary">
/// The boxes Diffs Only hides with Primarily Nodes on: also the unchanged target of a changed line
/// from a diff box, and a box kept only for holding one.
/// </param>
/// <param name="WithLeftOutNeighbors">The boxes it keeps that a line joins to a box it hides.</param>
public sealed record DiffFocusResult<TKey>(
  IReadOnlySet<TKey> Outside,
  IReadOnlySet<TKey> OutsidePrimary,
  IReadOnlySet<TKey> WithLeftOutNeighbors)
  where TKey : notnull
{
  /// <summary>Whether Diffs Only hides this box.</summary>
  public bool IsOutside(TKey key) => Outside.Contains(key);

  /// <summary>Whether Diffs Only hides this box with Primarily Nodes on.</summary>
  public bool IsOutsidePrimary(TKey key) => OutsidePrimary.Contains(key);

  /// <summary>Whether this box is kept and a line joins it to a box Diffs Only hides.</summary>
  public bool HasLeftOutNeighbors(TKey key) => WithLeftOutNeighbors.Contains(key);
}
