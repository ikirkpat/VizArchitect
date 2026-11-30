using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Lays out boxes that hold other boxes, inside out: an expanded box's children are laid out with
/// <see cref="BoxLayout"/> first, the box is sized around them, and only then is it placed among
/// its own siblings. Closed boxes are the usual size. Positions are in map units.
/// </summary>
public sealed class NestedBoxLayout
{
  /// <summary>The gap between an expanded box's edge and the boxes inside it.</summary>
  public const double Padding = 16;

  /// <summary>The room at the top of an expanded box for its kind label and name.</summary>
  public const double HeaderHeight = 44;

  /// <summary>The extra room in the header of an expanded type box that shows its base types.</summary>
  public const double BaseTypesLineHeight = 14;

  private readonly BoxLayout boxLayout = new BoxLayout();
  private readonly Dictionary<MapBoxViewModel, Measured> measured = new Dictionary<MapBoxViewModel, Measured>();
  private IReadOnlyList<LayoutEdge> edges = Array.Empty<LayoutEdge>();

  /// <summary>
  /// Forgets earlier measurements and uses these links when laying out boxes inside each other.
  /// Call before working with a new set of boxes.
  /// </summary>
  public void Reset(IReadOnlyList<LayoutEdge> links)
  {
    measured.Clear();
    edges = links;
  }

  /// <summary>
  /// How big a box is: the usual size when it's closed, or big enough to hold its children when
  /// it's expanded.
  /// </summary>
  public Size SizeOf(MapBoxViewModel box) => Measure(box).Size;

  /// <summary>
  /// Lays out boxes and everything inside them, the top boxes from (0, 0), keyed by each box's key.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> Layout(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlyList<LayoutEdge> links)
  {
    Reset(links);
    List<LayoutBox> layoutBoxes = boxes.Select(box => new LayoutBox(box.Key, SizeOf(box))).ToList();
    IReadOnlyDictionary<string, Rect> topSpots = boxLayout.Layout(layoutBoxes, links);

    Dictionary<string, Rect> spots = new Dictionary<string, Rect>();
    foreach (MapBoxViewModel box in boxes)
    {
      AddSpots(spots, box, topSpots[box.Key].TopLeft);
    }

    return spots;
  }

  /// <summary>
  /// The room at the top of a box, once expanded, for its text: its kind label and name, and its
  /// base types if it shows them.
  /// </summary>
  public static double HeaderHeightOf(MapBoxViewModel box)
  {
    if (box.BaseTypesText is null)
    {
      return HeaderHeight;
    }

    return HeaderHeight + BaseTypesLineHeight;
  }

  /// <summary>
  /// Puts a box with its top-left corner at a point, and every box inside it where it belongs.
  /// </summary>
  public void AddSpots(Dictionary<string, Rect> spots, MapBoxViewModel box, Point topLeft)
  {
    Measured size = Measure(box);
    spots[box.Key] = new Rect(topLeft, size.Size);

    Vector contentOffset = new Vector(topLeft.X + Padding, topLeft.Y + HeaderHeightOf(box));
    foreach (MapBoxViewModel child in OpenChildrenOf(box))
    {
      Rect childSpot = size.ChildSpots[child.Key];
      AddSpots(spots, child, childSpot.TopLeft + contentOffset);
    }
  }

  private Measured Measure(MapBoxViewModel box)
  {
    if (measured.TryGetValue(box, out Measured? known))
    {
      return known;
    }

    IReadOnlyList<MapBoxViewModel> children = OpenChildrenOf(box);
    if (children.Count == 0)
    {
      Measured closed = new Measured(BoxPlacements.BoxSize, new Dictionary<string, Rect>());
      measured[box] = closed;
      return closed;
    }

    List<LayoutBox> layoutBoxes = children.Select(child => new LayoutBox(child.Key, SizeOf(child))).ToList();
    IReadOnlyDictionary<string, Rect> childSpots = boxLayout.Layout(layoutBoxes, edges);
    Rect content = childSpots.Values.Aggregate((all, spot) => all.Union(spot));
    double width = Math.Max(BoxPlacements.BoxSize.Width, content.Right + (2 * Padding));
    double height = content.Bottom + HeaderHeightOf(box) + Padding;

    Measured expanded = new Measured(new Size(width, height), childSpots);
    measured[box] = expanded;
    return expanded;
  }

  private static IReadOnlyList<MapBoxViewModel> OpenChildrenOf(MapBoxViewModel box)
  {
    if (!box.IsExpanded)
    {
      return Array.Empty<MapBoxViewModel>();
    }

    return box.Children;
  }

  // A box's size, and where its children go inside its content area.
  private sealed record Measured(Size Size, IReadOnlyDictionary<string, Rect> ChildSpots);
}
