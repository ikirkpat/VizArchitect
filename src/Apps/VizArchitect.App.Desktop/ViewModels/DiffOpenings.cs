using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Which of the boxes Core opened for Expand Diffs a level keeps open: only those it would show
/// with something shown inside, so Expand Diffs never leaves a hidden box open or an open box
/// empty.
/// </summary>
public static class DiffOpenings
{
  /// <summary>
  /// The opened boxes to keep, outermost first. A box is kept when it isn't hidden, no box around it
  /// is hidden or dropped, and at least one box directly inside it isn't hidden.
  /// </summary>
  /// <param name="boxes">The level's top boxes, as Core gave them with the opened boxes open, before any hiding.</param>
  /// <param name="opened">The boxes Core opened.</param>
  /// <param name="isHidden">Whether the level hides a box, apart from the boxes around it.</param>
  public static IReadOnlyList<CodeBoxRef> KeptOf(
    IReadOnlyList<MapBoxViewModel> boxes,
    IReadOnlyCollection<CodeBoxRef> opened,
    Func<MapBoxViewModel, bool> isHidden)
  {
    HashSet<CodeBoxRef> openedSet = opened.ToHashSet();
    List<CodeBoxRef> kept = new List<CodeBoxRef>();
    Queue<MapBoxViewModel> waiting = new Queue<MapBoxViewModel>(boxes);
    while (waiting.Count > 0)
    {
      MapBoxViewModel box = waiting.Dequeue();
      if (isHidden(box))
      {
        continue;
      }

      bool isOpened = box.Node is CodeBoxRef node && openedSet.Contains(node);
      if (isOpened && !HasShownChild(box, isHidden))
      {
        continue;
      }

      if (isOpened)
      {
        kept.Add(box.Node!.Value);
      }

      foreach (MapBoxViewModel child in box.Children)
      {
        waiting.Enqueue(child);
      }
    }

    return kept;
  }

  private static bool HasShownChild(MapBoxViewModel box, Func<MapBoxViewModel, bool> isHidden)
  {
    return box.Children.Any(child => !isHidden(child));
  }
}
