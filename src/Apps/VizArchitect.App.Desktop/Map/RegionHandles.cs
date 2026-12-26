using Avalonia;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The spots on a selected region that size and turn it, and what dragging them does. A region is sized
/// and turned around its center, so the layers of an onion stay together.
/// </summary>
public static class RegionHandles
{
  // How far above a region its anchor is, in reaches.
  private const double AnchorGap = 5;

  // Off a rectangle, an edge spot this far toward a side, compared to the other way, sizes that way too.
  private const double SlantShare = 0.5;

  private const double FullTurn = 360;

  private static readonly double[] SideAngles = { 0, 90, 180, 270 };

  /// <summary>
  /// What's under a spot on a region with a shape of its own: its anchor, its outer edge or the edge of its
  /// middle. Null when it's none of them.
  /// </summary>
  /// <param name="outline">The region.</param>
  /// <param name="spot">The map spot.</param>
  /// <param name="reach">How far from an edge still counts, in map units.</param>
  public static RegionHandle? HandleAt(RegionOutline outline, Point spot, double reach)
  {
    if (Point.Distance(AnchorOf(outline, reach), spot) <= reach)
    {
      return new RegionHandle(RegionHandlePart.Anchor);
    }

    if (outline.DistanceToOuterEdge(spot) <= reach)
    {
      return EdgeHandle(RegionHandlePart.OuterEdge, outline, spot, reach);
    }

    bool isOnTheMiddle = outline.MiddleOutline is RegionOutline middle && middle.DistanceToOuterEdge(spot) <= reach;
    return isOnTheMiddle ? EdgeHandle(RegionHandlePart.InnerEdge, outline.MiddleOutline!, spot, reach) : null;
  }

  /// <summary>
  /// The border under a spot on a sub-region: with the one before or after it, or with free space. Null
  /// when it's none, such as the edge of the region they divide.
  /// </summary>
  /// <param name="region">The region that's divided.</param>
  /// <param name="parts">Its sub-regions, in order.</param>
  /// <param name="index">Which one is selected.</param>
  /// <param name="spot">The map spot.</param>
  /// <param name="reach">How far from a border still counts, in map units.</param>
  public static RegionHandle? BorderAt(RegionOutline region, IReadOnlyList<RegionOutline> parts, int index, Point spot, double reach)
  {
    IEnumerable<BorderLine> borders = region.IsSolidRectangle ? SidesOf(parts, index) : CutsOf(parts, index);
    BorderLine? nearest = borders
      .Where(border => DistanceToLine(spot, border.From, border.To) <= reach)
      .MinBy(border => DistanceToLine(spot, border.From, border.To));
    return nearest is null ? null : new RegionHandle(RegionHandlePart.Border, Border: nearest.Border);
  }

  /// <summary>
  /// Where a region's anchor is: above its top, the way it's turned.
  /// </summary>
  /// <param name="outline">The region.</param>
  /// <param name="reach">How near the pointer has to be to grab it, in map units.</param>
  public static Point AnchorOf(RegionOutline outline, double reach) => outline.SpotAtDepth(0, -AnchorGap * reach);

  /// <summary>
  /// Where to show that a region's edge can be dragged: in the middle of each side, and on a rectangle's
  /// corners.
  /// </summary>
  public static IReadOnlyList<Point> EdgeSpotsOf(RegionOutline outline)
  {
    IEnumerable<Point> sides = SideAngles.Select(angle => outline.SpotAtDepth(angle, 0));
    IEnumerable<Point> corners = outline.Shape == RegionShape.Rectangle ? outline.OuterCorners() : Array.Empty<Point>();
    return sides.Concat(corners).ToList();
  }

  /// <summary>
  /// The size of an outline when its edge is dragged, so the edge stays under the pointer.
  /// </summary>
  /// <param name="handle">The edge.</param>
  /// <param name="outline">The outline before the drag.</param>
  /// <param name="from">Where on the edge the drag started, on the map.</param>
  /// <param name="to">Where the pointer is.</param>
  /// <param name="least">The smallest size it may get.</param>
  public static Size ResizedBy(RegionHandle handle, RegionOutline outline, Point from, Point to, Size least)
  {
    Point start = outline.SpotWithin(from);
    Point end = outline.SpotWithin(to);
    if (outline.Shape == RegionShape.Circle)
    {
      Vector outward = (Vector)start;
      double across = outline.Size.Width * Vector.Dot((Vector)end, outward) / outward.SquaredLength;
      double kept = Math.Max(across, Math.Max(least.Width, least.Height));
      return new Size(kept, kept);
    }

    double width = handle.MovesWidth ? outline.Size.Width * end.X / start.X : outline.Size.Width;
    double height = handle.MovesHeight ? outline.Size.Height * end.Y / start.Y : outline.Size.Height;
    return new Size(Math.Max(width, least.Width), Math.Max(height, least.Height));
  }

  /// <summary>
  /// How far a region is turned within the one around it when its anchor is dragged to a spot, from 0 up to
  /// 360 degrees.
  /// </summary>
  /// <param name="center">The region's center on the map.</param>
  /// <param name="pointer">Where the pointer is.</param>
  /// <param name="turnAround">How far the region around it is turned on the map; 0 for none.</param>
  public static double TurnedTo(Point center, Point pointer, double turnAround)
  {
    Vector fromCenter = pointer - center;
    double turn = ConvexPolygon.AngleOf((Point)fromCenter) - turnAround;
    return ((turn % FullTurn) + FullTurn) % FullTurn;
  }

  private static RegionHandle EdgeHandle(RegionHandlePart part, RegionOutline outline, Point spot, double reach)
  {
    Point within = outline.SpotWithin(spot);
    double halfWidth = outline.Size.Width / 2;
    double halfHeight = outline.Size.Height / 2;
    double across = Math.Abs(within.X);
    double down = Math.Abs(within.Y);
    if (outline.Shape == RegionShape.Rectangle)
    {
      return new RegionHandle(part, across >= halfWidth - reach, down >= halfHeight - reach);
    }

    bool movesWidth = across / halfWidth >= SlantShare * down / halfHeight;
    bool movesHeight = down / halfHeight >= SlantShare * across / halfWidth;
    return new RegionHandle(part, movesWidth, movesHeight);
  }

  // The cuts at a slice's two ends. The first one's start is where the region starts, not a border.
  private static IEnumerable<BorderLine> CutsOf(IReadOnlyList<RegionOutline> parts, int index)
  {
    RegionOutline part = parts[index];
    if (index > 0)
    {
      (Point inner, Point outer) = part.CutAt(part.Start);
      yield return new BorderLine(index - 1, inner, outer);
    }

    (Point endInner, Point endOuter) = part.CutAt(part.Start + part.Sweep);
    yield return new BorderLine(index, endInner, endOuter);
  }

  // The sides of a smaller rectangle that aren't the region's own: beside it in its line, and the line's
  // own top and bottom.
  private static IEnumerable<BorderLine> SidesOf(IReadOnlyList<RegionOutline> parts, int index)
  {
    IReadOnlyList<Point> corners = parts[index].OuterCorners();
    int place = index % RegionSlicer.PartsInLine;
    int endOfLine = index - place + RegionSlicer.PartsInLine - 1;
    if (place < RegionSlicer.PartsInLine - 1)
    {
      yield return new BorderLine(index, corners[0], corners[1]);
    }

    if (endOfLine < parts.Count)
    {
      yield return new BorderLine(endOfLine, corners[1], corners[2]);
    }

    if (place > 0)
    {
      yield return new BorderLine(index - 1, corners[2], corners[3]);
    }

    if (index >= RegionSlicer.PartsInLine)
    {
      yield return new BorderLine(index - place - 1, corners[3], corners[0]);
    }
  }

  private static double DistanceToLine(Point spot, Point from, Point to)
  {
    Vector along = to - from;
    double position = along.SquaredLength == 0 ? 0 : Vector.Dot(spot - from, along) / along.SquaredLength;
    Point nearest = from + (along * Math.Clamp(position, 0, 1));
    return Point.Distance(spot, nearest);
  }

  // A border, and the place in the order of the sub-region that ends there.
  private sealed record BorderLine(int Border, Point From, Point To);
}
