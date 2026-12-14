using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where the tab bar draws its tabs, their close buttons and its + button, as a web browser lays
/// them out: tabs side by side from the left, as wide as they can be up to a most, narrowing as
/// more open so they and the + fit, down to a least.
/// </summary>
public static class TabStripLayout
{
  /// <summary>The bar's height.</summary>
  public const double Height = 32;

  /// <summary>The widest a tab gets, with room to spare.</summary>
  public const double MaxTabWidth = 220;

  /// <summary>The narrowest a tab gets, however many are open.</summary>
  public const double MinTabWidth = 56;

  /// <summary>The + button's width.</summary>
  public const double PlusWidth = 32;

  /// <summary>The space between a tab's sides and what's in it.</summary>
  public const double Padding = 8;

  /// <summary>The close button's width and height.</summary>
  public const double CloseSize = 16;

  /// <summary>
  /// Each tab's bounds, in order, in a bar <paramref name="width"/> wide.
  /// </summary>
  public static IReadOnlyList<Rect> TabRects(int count, double width)
  {
    double tabWidth = TabWidth(count, width);

    return Enumerable.Range(0, count)
      .Select(index => new Rect(index * tabWidth, 0, tabWidth, Height))
      .ToList();
  }

  /// <summary>
  /// The + button's bounds, right after the last of <paramref name="count"/> tabs.
  /// </summary>
  public static Rect PlusRect(int count, double width)
  {
    double tabsWidth = count * TabWidth(count, width);
    return new Rect(tabsWidth, 0, PlusWidth, Height);
  }

  /// <summary>
  /// The close button's bounds, at the right of a tab.
  /// </summary>
  public static Rect CloseRect(Rect tab)
  {
    double x = tab.Right - Padding - CloseSize;
    double y = tab.Center.Y - (CloseSize / 2);
    return new Rect(x, y, CloseSize, CloseSize);
  }

  /// <summary>
  /// The index of the tab under a point, or null when it's on none.
  /// </summary>
  public static int? TabAt(IReadOnlyList<Rect> tabs, Point point)
  {
    for (int index = 0; index < tabs.Count; index++)
    {
      if (tabs[index].Contains(point))
      {
        return index;
      }
    }

    return null;
  }

  private static double TabWidth(int count, double width)
  {
    if (count == 0)
    {
      return 0;
    }

    double room = Math.Max(0, width - PlusWidth);
    return Math.Clamp(room / count, MinTabWidth, MaxTabWidth);
  }
}
