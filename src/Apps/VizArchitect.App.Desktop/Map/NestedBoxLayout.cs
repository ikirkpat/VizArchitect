using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Lays out boxes that hold other boxes, inside out: an expanded box's children are placed first,
/// the box is sized around them, and only then is it placed among its own siblings. Closed boxes
/// are as big as their text needs, and at least the usual size. Positions are in map units.
/// </summary>
/// <remarks>
/// A child keeps its spot inside its box, as an offset from the top-left of the box's content area,
/// while the system is open: when its siblings change, when its box is collapsed and expanded
/// again, and when its box moves. Only children with no spot yet are laid out with
/// <see cref="GroupLayout"/>, below the ones already placed. A moved child can't go above or left of
/// the content area; its box grows to fit it on the right and below.
/// </remarks>
public sealed class NestedBoxLayout
{
  /// <summary>The gap between an expanded box's edge and the boxes inside it.</summary>
  public const double Padding = 16;

  /// <summary>The room at the top of an expanded box for its kind label and name.</summary>
  public const double HeaderHeight = 44;

  /// <summary>The extra room in the header of an expanded type box that shows its base types.</summary>
  public const double BaseTypesLineHeight = 14;

  private const double GapBelowPlacedChildren = 40;

  private readonly GroupLayout groupLayout = new GroupLayout();
  private readonly Func<MapBoxViewModel, Size> closedSizeOf;

  private readonly Dictionary<MapBoxViewModel, Measured> measured = new Dictionary<MapBoxViewModel, Measured>();
  private readonly Dictionary<string, Point> childOffsets = new Dictionary<string, Point>();
  private readonly Dictionary<string, Point> contentOrigins = new Dictionary<string, Point>();

  /// <summary>
  /// Creates a layout whose closed boxes are the size <paramref name="closedSizeOf"/> gives, or the
  /// usual size when it's null.
  /// </summary>
  /// <param name="closedSizeOf">How big a box is when closed: big enough for its text.</param>
  public NestedBoxLayout(Func<MapBoxViewModel, Size>? closedSizeOf = null)
  {
    this.closedSizeOf = closedSizeOf ?? (box => BoxPlacements.BoxSize);
  }

  /// <summary>
  /// Which way children with no spot yet are laid out inside their box.
  /// </summary>
  public LayoutOrientation Orientation { get; set; } = LayoutOrientation.TopToBottom;

  /// <summary>
  /// Forgets earlier measurements. Call before working with a new set of boxes. Children's spots
  /// are kept.
  /// </summary>
  public void Reset()
  {
    measured.Clear();
  }

  /// <summary>
  /// How big a box is: big enough for its text when it's closed, or also big enough to hold its
  /// children when it's expanded.
  /// </summary>
  public Size SizeOf(MapBoxViewModel box) => Measure(box).Size;

  /// <summary>
  /// Lays out boxes and everything inside them, the top boxes from (0, 0), keyed by each box's key.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> Layout(IReadOnlyList<MapBoxViewModel> boxes)
  {
    Reset();
    IReadOnlyDictionary<string, Rect> topSpots = LayOutInOneGroup(boxes);

    Dictionary<string, Rect> spots = new Dictionary<string, Rect>();
    foreach (MapBoxViewModel box in boxes)
    {
      AddSpots(spots, box, topSpots[box.Key].TopLeft);
    }

    return spots;
  }

  /// <summary>
  /// Moves a box inside an expanded box so its top-left corner is as near <paramref name="topLeft"/>
  /// as its box's content area allows. Returns false, changing nothing, for a box that isn't inside
  /// one placed by <see cref="AddSpots"/>.
  /// </summary>
  public bool MoveChild(string key, Point topLeft)
  {
    if (!contentOrigins.TryGetValue(key, out Point contentOrigin))
    {
      return false;
    }

    double left = Math.Max(0, topLeft.X - contentOrigin.X);
    double top = Math.Max(0, topLeft.Y - contentOrigin.Y);
    childOffsets[key] = new Point(left, top);
    measured.Clear();
    return true;
  }

  /// <summary>
  /// Forgets every child's spot, so children are laid out again.
  /// </summary>
  public void ForgetChildSpots()
  {
    childOffsets.Clear();
    contentOrigins.Clear();
    measured.Clear();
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
      contentOrigins[child.Key] = new Point(contentOffset.X, contentOffset.Y);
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
      Measured closed = new Measured(closedSizeOf(box), new Dictionary<string, Rect>());
      measured[box] = closed;
      return closed;
    }

    PlaceNewChildren(children);
    Dictionary<string, Rect> childSpots = children.ToDictionary(
      child => child.Key,
      child => new Rect(childOffsets[child.Key], SizeOf(child)));

    Rect content = childSpots.Values.Aggregate((all, spot) => all.Union(spot));
    double width = Math.Max(closedSizeOf(box).Width, content.Right + (2 * Padding));
    double height = content.Bottom + HeaderHeightOf(box) + Padding;

    Measured expanded = new Measured(new Size(width, height), childSpots);
    measured[box] = expanded;
    return expanded;
  }

  // Children with no spot yet are laid out together, below the children already placed.
  private void PlaceNewChildren(IReadOnlyList<MapBoxViewModel> children)
  {
    List<MapBoxViewModel> newChildren = children.Where(child => !childOffsets.ContainsKey(child.Key)).ToList();
    if (newChildren.Count == 0)
    {
      return;
    }

    IReadOnlyDictionary<string, Rect> layout = LayOutInOneGroup(newChildren);
    double top = TopForNewChildren(children);
    foreach (KeyValuePair<string, Rect> spot in layout)
    {
      childOffsets[spot.Key] = new Point(spot.Value.Left, spot.Value.Top + top);
    }
  }

  private IReadOnlyDictionary<string, Rect> LayOutInOneGroup(IReadOnlyList<MapBoxViewModel> boxes)
  {
    List<LayoutBox> layoutBoxes = boxes.Select(box => new LayoutBox(box.Key, SizeOf(box))).ToList();
    LayoutGroup group = new LayoutGroup(layoutBoxes, 0);
    return groupLayout.Layout(new[] { group }, Orientation);
  }

  private double TopForNewChildren(IReadOnlyList<MapBoxViewModel> children)
  {
    List<MapBoxViewModel> placed = children.Where(child => childOffsets.ContainsKey(child.Key)).ToList();
    if (placed.Count == 0)
    {
      return 0;
    }

    double bottom = placed.Max(child => childOffsets[child.Key].Y + SizeOf(child).Height);
    return bottom + GapBelowPlacedChildren;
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
