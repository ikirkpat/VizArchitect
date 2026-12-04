using System.Globalization;
using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Lays a method flow out as a tree, by its nodes' paths ("0", "0.1.2", ...): a node's steps sit
/// past it, side by side in the order they're written, with the node centered on them. Top to
/// bottom puts the steps in a row below their node; left to right, in a column right of it.
/// </summary>
public sealed class FlowTreeLayout
{
  /// <summary>The gap between a node and the steps under it.</summary>
  public const double LevelGap = 72;

  /// <summary>The gap between two steps side by side, and between their subtrees.</summary>
  public const double SiblingGap = 32;

  /// <summary>The room a class frame leaves around its members.</summary>
  public const double FramePadding = 10;

  /// <summary>The height of a class frame's header, which holds its label.</summary>
  public const double FrameHeaderHeight = 24;

  private const char PathSeparator = '.';
  private const int SegmentsPerStep = 2;

  /// <summary>
  /// Each node's bounds, keyed by its path, the first node's corner at (0, 0).
  /// </summary>
  /// <param name="nodes">The flow's nodes, each keyed by its path, at the size it's drawn.</param>
  /// <param name="orientation">Which way the steps go from their node.</param>
  public IReadOnlyDictionary<string, Rect> Lay(IReadOnlyList<LayoutBox> nodes, LayoutOrientation orientation)
  {
    Tree tree = new Tree(nodes, orientation);
    Dictionary<string, Rect> spots = new Dictionary<string, Rect>(nodes.Count);
    double crossStart = 0;
    foreach (LayoutBox root in tree.Roots)
    {
      tree.Place(root, crossStart, 0, spots);
      crossStart += tree.ExtentOf(root) + SiblingGap;
    }

    return spots;
  }

  /// <summary>
  /// A class frame's bounds: around its members, with room above them for its header.
  /// </summary>
  public static Rect FrameAround(IEnumerable<Rect> members)
  {
    Rect around = members.Aggregate((union, member) => union.Union(member));
    return new Rect(
      around.Left - FramePadding,
      around.Top - FramePadding - FrameHeaderHeight,
      around.Width + (2 * FramePadding),
      around.Height + (2 * FramePadding) + FrameHeaderHeight);
  }

  // The node holding a path's node, or null for a path with no node above it.
  private static string? ParentPathOf(string path)
  {
    string[] segments = path.Split(PathSeparator);
    if (segments.Length <= SegmentsPerStep)
    {
      return null;
    }

    return string.Join(PathSeparator, segments.Take(segments.Length - SegmentsPerStep));
  }

  // A step's place under its node: its branch, then where it is on the branch.
  private static (int Branch, int Index) PlaceOf(string path)
  {
    string[] segments = path.Split(PathSeparator);
    int branch = int.Parse(segments[^2], CultureInfo.InvariantCulture);
    int index = int.Parse(segments[^1], CultureInfo.InvariantCulture);
    return (branch, index);
  }

  // The nodes as a tree, measured along the way steps go (depth) and across it (cross).
  private sealed class Tree
  {
    private readonly LayoutOrientation orientation;
    private readonly Dictionary<string, List<LayoutBox>> children = new Dictionary<string, List<LayoutBox>>();
    private readonly Dictionary<string, double> extents = new Dictionary<string, double>();

    public Tree(IReadOnlyList<LayoutBox> nodes, LayoutOrientation orientation)
    {
      this.orientation = orientation;
      HashSet<string> paths = nodes.Select(node => node.Key).ToHashSet(StringComparer.Ordinal);
      List<LayoutBox> roots = new List<LayoutBox>();
      foreach (LayoutBox node in nodes)
      {
        string? parent = ParentPathOf(node.Key);
        if (parent is null || !paths.Contains(parent))
        {
          roots.Add(node);
          continue;
        }

        if (!children.TryGetValue(parent, out List<LayoutBox>? siblings))
        {
          siblings = new List<LayoutBox>();
          children[parent] = siblings;
        }

        siblings.Add(node);
      }

      foreach (List<LayoutBox> siblings in children.Values)
      {
        siblings.Sort((first, second) => PlaceOf(first.Key).CompareTo(PlaceOf(second.Key)));
      }

      Roots = roots;
    }

    public IReadOnlyList<LayoutBox> Roots { get; }

    // How much room across a node and everything under it takes.
    public double ExtentOf(LayoutBox node)
    {
      if (extents.TryGetValue(node.Key, out double known))
      {
        return known;
      }

      double extent = Math.Max(CrossOf(node.Size), ChildrenExtentOf(node));
      extents[node.Key] = extent;
      return extent;
    }

    // Places a node and everything under it in the room starting at crossStart, the node at depth.
    public void Place(LayoutBox node, double crossStart, double depth, Dictionary<string, Rect> spots)
    {
      double extent = ExtentOf(node);
      double childrenExtent = ChildrenExtentOf(node);
      double childStart = crossStart + ((extent - childrenExtent) / 2);
      double nodeCross = crossStart + ((extent - CrossOf(node.Size)) / 2);
      if (childrenExtent > 0)
      {
        nodeCross = childStart + (childrenExtent / 2) - (CrossOf(node.Size) / 2);
      }

      spots[node.Key] = RectAt(nodeCross, depth, node.Size);
      double childDepth = depth + DepthOf(node.Size) + LevelGap;
      foreach (LayoutBox child in ChildrenOf(node))
      {
        Place(child, childStart, childDepth, spots);
        childStart += ExtentOf(child) + SiblingGap;
      }
    }

    private double ChildrenExtentOf(LayoutBox node)
    {
      IReadOnlyList<LayoutBox> nodeChildren = ChildrenOf(node);
      if (nodeChildren.Count == 0)
      {
        return 0;
      }

      return nodeChildren.Sum(ExtentOf) + (SiblingGap * (nodeChildren.Count - 1));
    }

    private IReadOnlyList<LayoutBox> ChildrenOf(LayoutBox node)
    {
      return children.TryGetValue(node.Key, out List<LayoutBox>? nodeChildren) ? nodeChildren : Array.Empty<LayoutBox>();
    }

    private double CrossOf(Size size) => orientation == LayoutOrientation.TopToBottom ? size.Width : size.Height;

    private double DepthOf(Size size) => orientation == LayoutOrientation.TopToBottom ? size.Height : size.Width;

    private Rect RectAt(double cross, double depth, Size size)
    {
      if (orientation == LayoutOrientation.TopToBottom)
      {
        return new Rect(new Point(cross, depth), size);
      }

      return new Rect(new Point(depth, cross), size);
    }
  }
}
