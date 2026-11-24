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
  private const double BoxSpacing = 40;
  private const double WidthToHeightRatio = 1.6;

  /// <summary>
  /// Works out where each box goes, keyed by the box's key.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> Layout(IReadOnlyList<LayoutBox> boxes)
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

    SugiyamaLayoutSettings settings = new SugiyamaLayoutSettings();
    settings.NodeSeparation = BoxSpacing;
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
}
