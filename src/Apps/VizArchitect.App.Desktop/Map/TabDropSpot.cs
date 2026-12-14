using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where a tab dragged along a tab bar goes: before the tab under the pointer when it's over that
/// tab's first half, after it when over its second half, as in a web browser.
/// </summary>
public static class TabDropSpot
{
  /// <summary>
  /// The index the dragged tab goes to, from 0 (before the first tab) to the number of tabs (after
  /// the last).
  /// </summary>
  /// <param name="tabRects">Each tab's bounds along the bar, in order.</param>
  /// <param name="x">The pointer's distance along the bar.</param>
  public static int IndexAt(IReadOnlyList<Rect> tabRects, double x)
  {
    for (int index = 0; index < tabRects.Count; index++)
    {
      if (x < tabRects[index].Center.X)
      {
        return index;
      }
    }

    return tabRects.Count;
  }
}
