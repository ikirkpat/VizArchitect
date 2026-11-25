using Avalonia;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Layout.Layered;
using Microsoft.Msagl.Miscellaneous;
using MsaglPoint = Microsoft.Msagl.Core.Geometry.Point;
using MsaglRectangle = Microsoft.Msagl.Core.Geometry.Rectangle;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Places map boxes with MSAGL so none overlap. Positions are in map units, with the top-left of
/// the whole layout at (0, 0) and y growing downward, as Avalonia expects.
/// </summary>
public sealed class BoxLayout
{
  /// <summary>The gap between layers of linked boxes, room for a link's arrow and label.</summary>
  public const double LayerSpacing = 90;

  private const double BoxSpacing = 40;
  private const double WidthToHeightRatio = 1.6;

  /// <summary>
  /// Works out where each box goes, keyed by the box's key. Linked boxes go in layers, each link's
  /// source above its target, so the links don't overlap; links to boxes not being placed are
  /// left out.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> Layout(IReadOnlyList<LayoutBox> boxes, IReadOnlyList<LayoutEdge>? edges = null)
  {
    Dictionary<string, Rect> positions = new Dictionary<string, Rect>();
    if (boxes.Count == 0)
    {
      return positions;
    }

    GeometryGraph graph = new GeometryGraph();
    Dictionary<string, Node> nodes = new Dictionary<string, Node>();
    foreach (LayoutBox box in boxes)
    {
      ICurve outline = CurveFactory.CreateRectangle(box.Size.Width, box.Size.Height, new MsaglPoint(0, 0));
      Node node = new Node(outline, box.Key);
      graph.Nodes.Add(node);
      nodes.Add(box.Key, node);
    }

    IReadOnlyList<LayoutEdge> links = edges ?? Array.Empty<LayoutEdge>();
    AddEdges(graph, nodes, links);

    SugiyamaLayoutSettings settings = new SugiyamaLayoutSettings();
    settings.NodeSeparation = BoxSpacing;
    settings.LayerSeparation = LayerSpacing;
    settings.PackingAspectRatio = WidthToHeightRatio;
    LayoutHelpers.CalculateLayout(graph, settings, null, null);
    graph.UpdateBoundingBox();

    MsaglRectangle bounds = graph.BoundingBox;
    foreach (KeyValuePair<string, Node> entry in nodes)
    {
      MsaglRectangle box = entry.Value.BoundingBox;
      double left = box.Left - bounds.Left;
      double top = bounds.Top - box.Top;
      positions.Add(entry.Key, new Rect(left, top, box.Width, box.Height));
    }

    return positions;
  }

  private static void AddEdges(GeometryGraph graph, Dictionary<string, Node> nodes, IReadOnlyList<LayoutEdge> edges)
  {
    foreach (LayoutEdge edge in edges)
    {
      bool hasSource = nodes.TryGetValue(edge.SourceKey, out Node? source);
      bool hasTarget = nodes.TryGetValue(edge.TargetKey, out Node? target);
      if (!hasSource || !hasTarget || ReferenceEquals(source, target))
      {
        continue;
      }

      graph.Edges.Add(new Edge(source, target));
    }
  }
}
