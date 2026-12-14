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
  /// <summary>
  /// The gap between an expanded box's sides and bottom and the boxes inside it, and between its
  /// header and them.
  /// </summary>
  public const double Padding = 16;

  /// <summary>The room at the top of an expanded box for its kind label and name.</summary>
  public const double HeaderHeight = 44;

  /// <summary>The extra room in the header of an expanded type box that shows its base types.</summary>
  public const double BaseTypesLineHeight = 14;

  /// <summary>The room for one level's line in a folded box's header: its kind label and name.</summary>
  public const double LabelLineHeight = 22;

  /// <summary>
  /// The extra room on a level's line in a folded box's header for its status, under its name,
  /// such as when a build unit's code was last generated.
  /// </summary>
  public const double StatusLineHeight = 16;

  /// <summary>How much further right each level's line in a folded box's header starts.</summary>
  public const double LabelIndent = 16;

  private const double GapBelowPlacedChildren = 40;

  private readonly GroupLayout groupLayout = new GroupLayout();
  private readonly Func<MapBoxViewModel, Size> closedSizeOf;

  private readonly Dictionary<MapBoxViewModel, Measured> measured = new Dictionary<MapBoxViewModel, Measured>();
  private readonly Dictionary<string, Point> childOffsets = new Dictionary<string, Point>();
  private readonly Dictionary<string, Point> contentOrigins = new Dictionary<string, Point>();
  private readonly Dictionary<string, FoldedChain> chains = new Dictionary<string, FoldedChain>();
  private IReadOnlySet<string> foldedKeys = new HashSet<string>();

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
    chains.Clear();
  }

  /// <summary>
  /// Sets which expanded boxes fold into their only child, as <see cref="BoxFolding"/> works them
  /// out, so each run of them is laid out as one folded box. Forgets earlier measurements.
  /// </summary>
  /// <param name="keys">The keys of the boxes that fold into their only child.</param>
  public void UseFolds(IReadOnlySet<string> keys)
  {
    foldedKeys = keys;
    Reset();
  }

  /// <summary>
  /// The folded box a box is a level of, or null when it isn't folded. Known once the box's top
  /// level has been measured or laid out.
  /// </summary>
  public FoldedChain? FoldedChainOf(string key) => chains.GetValueOrDefault(key);

  /// <summary>
  /// Where a level's line is drawn in a folded box's header: one line per level from the top,
  /// each indented one step more than the one above, to the box's right edge.
  /// </summary>
  /// <param name="box">The whole folded box.</param>
  /// <param name="chain">The levels the folded box stands for.</param>
  /// <param name="index">The level's place in its chain, from the top level at 0.</param>
  public static Rect LabelLineIn(Rect box, FoldedChain chain, int index)
  {
    double indent = index * LabelIndent;
    double top = box.Top + chain.LineOffsetOf(index);
    return new Rect(box.Left + indent, top, box.Width - indent, chain.LineHeights[index]);
  }

  /// <summary>
  /// How tall a level's line is in a folded box's header: room for its kind label and name, and
  /// for its status under them when it has one.
  /// </summary>
  public static double LabelLineHeightOf(MapBoxViewModel level)
  {
    if (level.StatusText is null)
    {
      return LabelLineHeight;
    }

    return LabelLineHeight + StatusLineHeight;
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
  /// Takes where another layout put the boxes inside expanded boxes, and its orientation.
  /// </summary>
  public void CopyFrom(NestedBoxLayout other)
  {
    Orientation = other.Orientation;
    Refill(childOffsets, other.childOffsets);
    Refill(contentOrigins, other.contentOrigins);
    measured.Clear();
  }

  private static void Refill(Dictionary<string, Point> kept, Dictionary<string, Point> copied)
  {
    kept.Clear();
    foreach (KeyValuePair<string, Point> entry in copied)
    {
      kept[entry.Key] = entry.Value;
    }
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
  /// The room at the top of a box, once expanded, for its text: its kind label and name, or one
  /// line per level when it's the last level of a folded box, and its base types if it shows them.
  /// </summary>
  public double HeaderHeightOf(MapBoxViewModel box)
  {
    double baseTypesHeight = box.BaseTypesText is null ? 0 : BaseTypesLineHeight;
    FoldedChain? chain = FoldedChainOf(box.Key);
    if (chain is null || chain.Last != box.Key)
    {
      return HeaderHeight + baseTypesHeight;
    }

    return chain.LinesHeight + baseTypesHeight;
  }

  /// <summary>
  /// Puts a box with its top-left corner at a point, and every box inside it where it belongs.
  /// </summary>
  public void AddSpots(Dictionary<string, Rect> spots, MapBoxViewModel box, Point topLeft)
  {
    MapBoxViewModel shown = LastLevelOf(box);
    Measured size = Measure(box);
    Rect whole = new Rect(topLeft, size.Size);
    AddLabelLineSpots(spots, box.Key, whole);
    spots[shown.Key] = whole;

    Vector contentOffset = new Vector(topLeft.X + Padding, topLeft.Y + HeaderHeightOf(shown) + Padding);
    foreach (MapBoxViewModel child in OpenChildrenOf(shown))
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

    MapBoxViewModel shown = LastLevelOf(box);
    IReadOnlyList<MapBoxViewModel> children = OpenChildrenOf(shown);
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
    double width = Math.Max(TextWidthOf(box), content.Right + (2 * Padding));
    double height = content.Bottom + HeaderHeightOf(shown) + (2 * Padding);

    Measured expanded = new Measured(new Size(width, height), childSpots);
    measured[box] = expanded;
    return expanded;
  }

  // The box itself when it doesn't fold; otherwise the last level of the run it starts, noting the
  // run so each of its levels can find it.
  private MapBoxViewModel LastLevelOf(MapBoxViewModel box)
  {
    if (!foldedKeys.Contains(box.Key))
    {
      return box;
    }

    List<string> keys = new List<string>();
    List<double> lineHeights = new List<double>();
    MapBoxViewModel level = box;
    while (foldedKeys.Contains(level.Key) && level.Children.Count == 1)
    {
      keys.Add(level.Key);
      lineHeights.Add(LabelLineHeightOf(level));
      level = level.Children[0];
    }

    keys.Add(level.Key);
    lineHeights.Add(LabelLineHeightOf(level));
    FoldedChain chain = new FoldedChain(keys, lineHeights);
    foreach (string key in keys)
    {
      chains[key] = chain;
    }

    return level;
  }

  // The levels above a folded box's last one get their label lines as their spots.
  private void AddLabelLineSpots(Dictionary<string, Rect> spots, string topKey, Rect whole)
  {
    FoldedChain? chain = FoldedChainOf(topKey);
    if (chain is null)
    {
      return;
    }

    for (int index = 0; index < chain.Keys.Count - 1; index++)
    {
      spots[chain.Keys[index]] = LabelLineIn(whole, chain, index);
    }
  }

  // How wide a box must be for its own text; a folded box, for every level's indented line.
  private double TextWidthOf(MapBoxViewModel box)
  {
    FoldedChain? chain = FoldedChainOf(box.Key);
    if (chain is null)
    {
      return closedSizeOf(box).Width;
    }

    double width = 0;
    MapBoxViewModel level = box;
    for (int index = 0; index < chain.Keys.Count; index++)
    {
      if (index > 0)
      {
        level = level.Children[0];
      }

      double lineWidth = closedSizeOf(level).Width + (index * LabelIndent);
      width = Math.Max(width, lineWidth);
    }

    return width;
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
