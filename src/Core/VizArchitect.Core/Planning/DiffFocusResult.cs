using VizArchitect.Core.Api;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Which boxes Show Only Diffs hides on one level of the map, for each way Primarily Nodes and Show
/// Removed can be set, and, of the boxes it keeps with both at their starting values, the ones a
/// line joins to a hidden one.
/// </summary>
/// <typeparam name="TKey">What names a box on the level.</typeparam>
/// <param name="Outside">The boxes Show Only Diffs hides.</param>
/// <param name="OutsidePrimary">
/// The boxes it hides with Primarily Nodes on: also the unchanged target of a changed line from a
/// diff box, and a box kept only for holding one.
/// </param>
/// <param name="OutsideLessRemoved">
/// The boxes it hides with Show Removed off: also removed boxes, and boxes kept only by a line that
/// is wholly removed or touches a removed box.
/// </param>
/// <param name="OutsidePrimaryLessRemoved">The boxes it hides with Primarily Nodes on and Show Removed off.</param>
/// <param name="WithLeftOutNeighbors">The boxes kept in <paramref name="Outside"/>'s rule that a line joins to a box it hides.</param>
public sealed record DiffFocusResult<TKey>(
  IReadOnlySet<TKey> Outside,
  IReadOnlySet<TKey> OutsidePrimary,
  IReadOnlySet<TKey> OutsideLessRemoved,
  IReadOnlySet<TKey> OutsidePrimaryLessRemoved,
  IReadOnlySet<TKey> WithLeftOutNeighbors)
  where TKey : notnull
{
  /// <summary>Whether Show Only Diffs hides this box.</summary>
  public bool IsOutside(TKey key) => Outside.Contains(key);

  /// <summary>Whether Show Only Diffs hides this box with Primarily Nodes on.</summary>
  public bool IsOutsidePrimary(TKey key) => OutsidePrimary.Contains(key);

  /// <summary>Whether Show Only Diffs hides this box with Show Removed off.</summary>
  public bool IsOutsideLessRemoved(TKey key) => OutsideLessRemoved.Contains(key);

  /// <summary>Whether Show Only Diffs hides this box with Primarily Nodes on and Show Removed off.</summary>
  public bool IsOutsidePrimaryLessRemoved(TKey key) => OutsidePrimaryLessRemoved.Contains(key);

  /// <summary>Whether this box is kept and a line joins it to a box Show Only Diffs hides.</summary>
  public bool HasLeftOutNeighbors(TKey key) => WithLeftOutNeighbors.Contains(key);

  /// <summary>Every answer for this box, as the API carries it.</summary>
  public DiffMarksDto MarksOf(TKey key)
  {
    bool isOutside = IsOutside(key);
    bool isOutsidePrimary = IsOutsidePrimary(key);
    bool isOutsideLessRemoved = IsOutsideLessRemoved(key);
    bool isOutsidePrimaryLessRemoved = IsOutsidePrimaryLessRemoved(key);
    return new DiffMarksDto(isOutside, isOutsidePrimary, isOutsideLessRemoved, isOutsidePrimaryLessRemoved);
  }
}
