using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Works out what a drag of one code item's box means when it's released on another code box: the
/// item moves into that box, as Paste would move it. A drag of several boxes, of a box that isn't a
/// code item's, onto empty space, onto a folded box's label line, or onto the box the item is
/// already in only moves boxes.
/// </summary>
public static class CodeMoveDrop
{
  /// <summary>
  /// The key of the code box the dragged item moves into, or null when the drag moves nothing.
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
    if (dragged.Count != 1 || !CodeMoveMenu.CanMove(dragged[0]))
    {
      return null;
    }

    MapBoxViewModel item = dragged[0];
    HashSet<string> itemAndInside = item.WithDescendants().Select(box => box.Key).ToHashSet();
    MapBoxViewModel? target = boxes
      .SelectMany(box => box.WithDescendants())
      .Where(box => box.Node is not null && !itemAndInside.Contains(box.Key) && !placements.IsLabelLine(box.Key))
      .Where(box => placements.All.TryGetValue(box.Key, out Rect spot) && spot.Contains(releasePoint))
      .OrderBy(box => placements.All[box.Key].Width * placements.All[box.Key].Height)
      .FirstOrDefault();

    bool isAlreadyIn = target?.Children.Any(child => child.Key == item.Key) == true;
    return isAlreadyIn ? null : target?.Key;
  }
}
