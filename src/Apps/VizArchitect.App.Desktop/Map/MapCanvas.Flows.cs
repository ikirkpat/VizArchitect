using Avalonia;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// How a method flow's boxes are drawn: decisions as diamonds, loops as hexagons, exits as circles,
/// try blocks with a doubled border, and class boxes as frames labeled in their header.
/// </summary>
public partial class MapCanvas
{
  private const double TryBlockInset = 4;

  private static readonly IBrush ClassFrameFill = new SolidColorBrush(Color.FromArgb(0x14, 0x4A, 0x6F, 0x9C));

  // Whether the box is drawn as one of the flow's outlines, not a rounded rectangle.
  private static bool HasFlowOutline(BoxShape shape)
  {
    return shape is BoxShape.Decision or BoxShape.Loop or BoxShape.TryBlock or BoxShape.Exit;
  }

  // How much room a flow outline needs beside its text: a diamond or hexagon narrows to its
  // points, so it needs as much as it is high.
  private static double FlowSideRoomOf(BoxShape shape, double height)
  {
    return shape is BoxShape.Decision or BoxShape.Loop ? height : height / 2;
  }

  private static void DrawFlowOutline(DrawingContext context, BoxShape shape, IBrush fill, Pen border, Rect bounds)
  {
    switch (shape)
    {
      case BoxShape.Decision:
        context.DrawGeometry(fill, border, DiamondIn(bounds));
        return;
      case BoxShape.Loop:
        context.DrawGeometry(fill, border, HexagonIn(bounds));
        return;
      case BoxShape.Exit:
        context.DrawEllipse(fill, border, bounds.Center, bounds.Width / 2, bounds.Height / 2);
        return;
      default:
        context.DrawRectangle(fill, border, bounds);
        context.DrawRectangle(null, border, bounds.Deflate(TryBlockInset));
        return;
    }
  }

  // A class box: a light frame around its members, with where its type is in the header.
  private static void DrawClassFrame(DrawingContext context, MapBoxViewModel box, Rect bounds, Pen border)
  {
    context.DrawRectangle(ClassFrameFill, border, bounds, BoxCornerRadius, BoxCornerRadius);
    FormattedText label = LineText(box.Name, KindLabelFontSize, KindLabelColor);
    double top = bounds.Top + FlowTreeLayout.FramePadding + ((FlowTreeLayout.FrameHeaderHeight - label.Height) / 2);
    context.DrawText(label, new Point(bounds.Left + FlowTreeLayout.FramePadding, top));
  }

  private static Geometry DiamondIn(Rect bounds)
  {
    return PolygonOf(
      new Point(bounds.Center.X, bounds.Top),
      new Point(bounds.Right, bounds.Center.Y),
      new Point(bounds.Center.X, bounds.Bottom),
      new Point(bounds.Left, bounds.Center.Y));
  }

  private static Geometry HexagonIn(Rect bounds)
  {
    double point = bounds.Height / 2;
    return PolygonOf(
      new Point(bounds.Left + point, bounds.Top),
      new Point(bounds.Right - point, bounds.Top),
      new Point(bounds.Right, bounds.Center.Y),
      new Point(bounds.Right - point, bounds.Bottom),
      new Point(bounds.Left + point, bounds.Bottom),
      new Point(bounds.Left, bounds.Center.Y));
  }

  private static Geometry PolygonOf(params Point[] corners)
  {
    StreamGeometry geometry = new StreamGeometry();
    using (StreamGeometryContext outline = geometry.Open())
    {
      outline.BeginFigure(corners[0], true);
      foreach (Point corner in corners.Skip(1))
      {
        outline.LineTo(corner);
      }

      outline.EndFigure(true);
    }

    return geometry;
  }
}
