using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where the parts of a link go on the map, in map units: the line between two boxes, its
/// arrowhead and its label. Kept apart from the canvas so it can be unit tested.
/// </summary>
public static class LinkGeometry
{
  /// <summary>How far apart side-by-side lines between the same two boxes are.</summary>
  public const double LineSpacing = 14;

  /// <summary>The size of a source point's icon beside a hovered box.</summary>
  public const double IconSize = 22;

  /// <summary>How close a point must be to a line, in map units, to count as on it.</summary>
  public const double LineHitTolerance = 6;

  private const double IconGap = 4;
  private const double LoopReach = 28;
  private const double LoopLabelGap = 6;
  private const double ArrowLength = 12;
  private const double ArrowHalfWidth = 5;

  /// <summary>
  /// How far sideways line number <paramref name="index"/> of <paramref name="count"/> lines
  /// between the same two boxes is moved, so all of them show. One line isn't moved.
  /// </summary>
  public static double SideOffset(int index, int count)
  {
    double middle = (count - 1) / 2.0;
    return (index - middle) * LineSpacing;
  }

  /// <summary>
  /// The line from one box to another: from the edge of <paramref name="from"/> facing
  /// <paramref name="to"/>, to the edge of <paramref name="to"/>, moved sideways by
  /// <paramref name="sideOffset"/>.
  /// </summary>
  public static LineEnds LineEnds(Rect from, Rect to, double sideOffset)
  {
    Vector sideways = UnitNormal(from.Center, to.Center) * sideOffset;
    Point fromCenter = from.Center + sideways;
    Point toCenter = to.Center + sideways;

    Point start = EdgeTowards(from, fromCenter, toCenter);
    Point end = EdgeTowards(to, toCenter, fromCenter);
    return new LineEnds(start, end);
  }

  /// <summary>
  /// Line number <paramref name="index"/> of <paramref name="count"/> lines between the same two
  /// boxes, from <paramref name="from"/> to <paramref name="to"/>, with its label. The pair of boxes
  /// has one order; a line that <paramref name="runsBack"/> goes from the pair's second box to its
  /// first. Its sideways move and its label's place are both measured the pair's way, so lines
  /// running opposite ways are drawn apart, not on top of each other.
  /// </summary>
  public static SideBySideLine SideBySide(Rect from, Rect to, int index, int count, bool runsBack)
  {
    double sideOffset = SideOffset(index, count);
    int labelIndex = index;
    if (runsBack)
    {
      sideOffset = -sideOffset;
      labelIndex = count - 1 - index;
    }

    LineEnds ends = LineEnds(from, to, sideOffset);
    Point labelSpot = LabelSpot(ends, labelIndex, count);
    return new SideBySideLine(ends, labelSpot);
  }

  /// <summary>
  /// The line from a box to a point, such as the pointer while linking.
  /// </summary>
  public static LineEnds LineEnds(Rect from, Point to)
  {
    Point start = EdgeTowards(from, from.Center, to);
    return new LineEnds(start, to);
  }

  /// <summary>
  /// The loop for a line from a box back to itself, such as a method calling itself: out of the
  /// box's right edge above its middle and back in below it.
  /// </summary>
  public static SelfLoop SelfLoop(Rect box)
  {
    double quarterHeight = box.Height / 4;
    Point start = new Point(box.Right, box.Center.Y - quarterHeight);
    Point end = new Point(box.Right, box.Center.Y + quarterHeight);
    Point outTop = new Point(box.Right + LoopReach, start.Y);
    Point outBottom = new Point(box.Right + LoopReach, end.Y);
    Point labelSpot = new Point(outTop.X + LoopLabelGap, box.Center.Y);
    return new SelfLoop(start, outTop, outBottom, end, labelSpot);
  }

  /// <summary>
  /// The arrowhead at the end of a line.
  /// </summary>
  public static ArrowHead ArrowHead(LineEnds line)
  {
    Vector along = UnitDirection(line.Start, line.End);
    Vector sideways = new Vector(-along.Y, along.X);
    Point back = line.End - (along * ArrowLength);

    Point left = back - (sideways * ArrowHalfWidth);
    Point right = back + (sideways * ArrowHalfWidth);
    return new ArrowHead(left, right);
  }

  /// <summary>
  /// Where a line's label goes: its middle.
  /// </summary>
  public static Point LabelSpot(LineEnds line) => LabelSpot(line, 0, 1);

  /// <summary>
  /// Where the label of line number <paramref name="index"/> of <paramref name="count"/> side-by-side
  /// lines goes: spread evenly along the line, so the labels don't sit on top of each other. One
  /// line's label goes in its middle.
  /// </summary>
  public static Point LabelSpot(LineEnds line, int index, int count)
  {
    double share = (index + 1.0) / (count + 1.0);
    Vector along = line.End - line.Start;
    return line.Start + (along * share);
  }

  /// <summary>
  /// Where a box's <paramref name="count"/> source point icons go: side by side, just right of the
  /// box, level with its top.
  /// </summary>
  public static IReadOnlyList<Rect> IconSpots(Rect box, int count)
  {
    List<Rect> spots = new List<Rect>();
    for (int index = 0; index < count; index++)
    {
      double left = box.Right + IconGap + (index * (IconSize + IconGap));
      spots.Add(new Rect(left, box.Top, IconSize, IconSize));
    }

    return spots;
  }

  /// <summary>
  /// The index of the icon spot under a point, or null if it's over none.
  /// </summary>
  public static int? IconAt(IReadOnlyList<Rect> spots, Point point)
  {
    for (int index = 0; index < spots.Count; index++)
    {
      if (spots[index].Contains(point))
      {
        return index;
      }
    }

    return null;
  }

  /// <summary>
  /// Whether a point is close enough to a line, between its ends, to count as on it.
  /// </summary>
  public static bool IsNearLine(Point point, LineEnds line)
  {
    Vector along = line.End - line.Start;
    double lengthSquared = (along.X * along.X) + (along.Y * along.Y);
    if (lengthSquared == 0)
    {
      return false;
    }

    Vector fromStart = point - line.Start;
    double share = ((fromStart.X * along.X) + (fromStart.Y * along.Y)) / lengthSquared;
    if (share < 0 || share > 1)
    {
      return false;
    }

    Point nearest = line.Start + (along * share);
    Vector gap = point - nearest;
    return gap.Length <= LineHitTolerance;
  }

  /// <summary>
  /// Whether a point is on a hovered box or on the strip beside it that holds its icons, including
  /// the gap between the two, so moving from the box to an icon never leaves the hover.
  /// </summary>
  public static bool IsInHoverZone(Rect box, IReadOnlyList<Rect> iconSpots, Point point)
  {
    if (box.Contains(point))
    {
      return true;
    }

    if (iconSpots.Count == 0)
    {
      return false;
    }

    double stripRight = iconSpots.Max(spot => spot.Right);
    Rect strip = new Rect(box.Right, box.Top, stripRight - box.Right, IconSize);
    return strip.Contains(point);
  }

  // Where the ray from the box's center towards a point leaves the box.
  private static Point EdgeTowards(Rect box, Point center, Point towards)
  {
    Vector direction = towards - center;
    if (direction.X == 0 && direction.Y == 0)
    {
      return center;
    }

    double scaleX = ScaleToReach(box.Width / 2, direction.X);
    double scaleY = ScaleToReach(box.Height / 2, direction.Y);
    double scale = Math.Min(Math.Min(scaleX, scaleY), 1);
    return center + (direction * scale);
  }

  // How much of a step is needed to move half a box's size; a step of zero never gets there.
  private static double ScaleToReach(double halfSize, double step)
  {
    if (step == 0)
    {
      return double.PositiveInfinity;
    }

    return halfSize / Math.Abs(step);
  }

  private static Vector UnitDirection(Point from, Point to)
  {
    Vector direction = to - from;
    double length = direction.Length;
    if (length == 0)
    {
      return new Vector(1, 0);
    }

    return direction / length;
  }

  private static Vector UnitNormal(Point from, Point to)
  {
    Vector along = UnitDirection(from, to);
    return new Vector(-along.Y, along.X);
  }
}
