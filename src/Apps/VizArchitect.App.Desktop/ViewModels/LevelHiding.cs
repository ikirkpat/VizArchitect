namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The rule a map level hides boxes by: Hide's list, Show Only Diffs and Show Removed, each apart
/// from the boxes brought back by hand. Immutable once made, so a copy can be read off the UI
/// thread while the level changes.
/// </summary>
public sealed class LevelHiding
{
  private readonly IReadOnlySet<string> hiddenKeys;
  private readonly bool isDiffsOnly;
  private readonly bool isPrimarilyNodes;
  private readonly bool isShowingRemoved;
  private readonly IReadOnlySet<string> shownByHand;
  private readonly IReadOnlySet<string> shownRemovedByHand;

  /// <summary>
  /// Makes the rule from a level's hiding state. The sets are kept as given, so pass copies for a
  /// rule that must not change.
  /// </summary>
  /// <param name="hiddenKeys">The keys of the boxes in Hide's list.</param>
  /// <param name="isDiffsOnly">Whether View → Diffs → Show Only Diffs is on.</param>
  /// <param name="isPrimarilyNodes">Whether View → Diffs → Primarily Nodes is on.</param>
  /// <param name="isShowingRemoved">Whether View → Diffs → Show Removed is on.</param>
  /// <param name="shownByHand">The keys of the boxes brought back while Show Only Diffs hides them.</param>
  /// <param name="shownRemovedByHand">The keys of the removed boxes brought back while Show Removed is off.</param>
  public LevelHiding(
    IReadOnlySet<string> hiddenKeys,
    bool isDiffsOnly,
    bool isPrimarilyNodes,
    bool isShowingRemoved,
    IReadOnlySet<string> shownByHand,
    IReadOnlySet<string> shownRemovedByHand)
  {
    this.hiddenKeys = hiddenKeys;
    this.isDiffsOnly = isDiffsOnly;
    this.isPrimarilyNodes = isPrimarilyNodes;
    this.isShowingRemoved = isShowingRemoved;
    this.shownByHand = shownByHand;
    this.shownRemovedByHand = shownRemovedByHand;
  }

  /// <summary>
  /// Whether the box is hidden: in Hide's list, or hidden by Show Only Diffs or Show Removed. The
  /// boxes inside a hidden box are off the map too, but this asks only about the box itself.
  /// </summary>
  public bool IsHidden(MapBoxViewModel box)
  {
    return hiddenKeys.Contains(box.Key) || IsHiddenByDiffsOnly(box) || IsHiddenByShowRemoved(box);
  }

  /// <summary>
  /// Whether Show Only Diffs hides the box: it's on, Core marks the box outside the diffs it keeps
  /// (the primary diffs with Primarily Nodes on, without removed items with Show Removed off), and
  /// the box wasn't brought back by hand.
  /// </summary>
  public bool IsHiddenByDiffsOnly(MapBoxViewModel box)
  {
    if (!isDiffsOnly || shownByHand.Contains(box.Key))
    {
      return false;
    }

    return box.DiffMarks.IsOutside(isPrimarilyNodes, isShowingRemoved);
  }

  /// <summary>
  /// Whether Show Removed hides the box: it's off, the plan removes the box, and the box wasn't
  /// brought back by hand.
  /// </summary>
  public bool IsHiddenByShowRemoved(MapBoxViewModel box)
  {
    return !isShowingRemoved && box.IsRemoved && !shownRemovedByHand.Contains(box.Key);
  }
}
