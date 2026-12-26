using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Works out what a drag of code items' boxes means when it's released on another code box: the
/// items move into that box, as Paste would move them. A drag that has a box that isn't a code
/// item's, or that's released on empty space, a folded box's label line, or the box every item is
/// already in only moves boxes.
/// </summary>
public static class CodeMoveDrop
{
  /// <summary>
  /// The key of the code box the dragged items move into, or null when the drag moves nothing.
  /// </summary>
  /// <param name="dragged">The boxes dragged.</param>
  /// <param name="releasePoint">Where the pointer was released, in map units.</param>
  /// <param name="placements">Where every box sits.</param>
  /// <param name="boxes">Every box on the level.</param>
  public static string? TargetOf(
    IReadOnlyList<MapBoxViewModel> dragged,
    Point releasePoint,
    BoxPlacements placements,
    IReadOnlyList<MapBoxViewModel> boxes)
  {
    if (dragged.Count == 0 || !dragged.All(CodeMoveMenu.CanMove))
    {
      return null;
    }

    HashSet<string> itemsAndInside = dragged.SelectMany(item => item.WithDescendants()).Select(box => box.Key).ToHashSet();
    MapBoxViewModel? target = boxes
      .SelectMany(box => box.WithDescendants())
      .Where(box => box.Node is not null && !box.IsRegion && !itemsAndInside.Contains(box.Key) && !placements.IsLabelLine(box.Key))
      .Where(box => placements.All.TryGetValue(box.Key, out Rect spot) && spot.Contains(releasePoint))
      .OrderBy(box => placements.All[box.Key].Width * placements.All[box.Key].Height)
      .FirstOrDefault();

    return target is null || CodeMoveMenu.ItemsToMove(dragged, target).Count == 0 ? null : target.Key;
  }
}
