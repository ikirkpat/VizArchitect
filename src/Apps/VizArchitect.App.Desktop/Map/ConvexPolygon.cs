using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A closed shape with no dents, around the spot (0, 0). Directions are angles in degrees, clockwise
/// from straight up.
/// </summary>
public sealed class ConvexPolygon
{
  private const double FullTurn = 360;

  private readonly PolygonSides sides;
  private readonly IReadOnlyList<double> cornerAngles;
  private readonly IReadOnlyList<double> cornerAreas;

  /// <param name="corners">The corners in clockwise order.</param>
  public ConvexPolygon(IReadOnlyList<Point> corners)
  {
    Corners = StartingAtTheTop(corners);
    sides = new PolygonSides(Corners);
    cornerAngles = Corners.Select(AngleOf).ToList();
    cornerAreas = AreasUpToCorners(Corners);
  }

  /// <summary>The corners, clockwise. The first is the first one at or after straight up.</summary>
  public IReadOnlyList<Point> Corners { get; }

  /// <summary>The area it covers.</summary>
  public double Area => cornerAreas[^1];

  /// <summary>The direction of a spot, from 0 up to 360.</summary>
  public static double AngleOf(Point spot)
  {
    double degrees = Math.Atan2(spot.X, -spot.Y) * 180 / Math.PI;
    if (degrees < 0)
    {
      degrees += FullTurn;
    }

    return degrees;
  }

  /// <summary>The spot this far from (0, 0) in a direction.</summary>
  public static Point SpotToward(double angle, double distance)
  {
    double radians = angle * Math.PI / 180;

    return new Point(distance * Math.Sin(radians), -distance * Math.Cos(radians));
  }

  /// <summary>How far inside the edge a spot is; less than 0 when it's outside.</summary>
  public double DepthOf(Point spot) => sides.LeastDepthOf(spot);

  /// <summary>How far a spot outside is from the nearest edge; 0 when it's inside.</summary>
  public double DistanceTo(Point spot) => DepthOf(spot) >= 0 ? 0 : sides.LeastDistanceTo(spot);

  /// <summary>
  /// The spot in a direction that's this far inside the edge. When the shape is too small for that, the
  /// spot is (0, 0).
  /// </summary>
  public Point SpotAtDepth(double angle, double depth)
  {
    double reach = sides.ReachAtDepth(SpotToward(angle, 1), depth);

    return SpotToward(angle, Math.Max(0, reach));
  }

  /// <summary>The same as <see cref="SpotAtDepth"/> for many directions at one depth, much faster.</summary>
  public IReadOnlyList<Point> SpotsAtDepth(IReadOnlyList<double> angles, double depth)
  {
    List<Point> directions = angles.Select(angle => SpotToward(angle, 1)).ToList();
    double[] reaches = sides.ReachesAtDepth(directions, depth);

    return directions.Select((direction, index) => direction * Math.Max(0, reaches[index])).ToList();
  }

  /// <summary>How many times bigger it has to be to hold all of these; less than 1 when it could be smaller.</summary>
  public double ScaleToHold(IReadOnlyList<LayoutCircle> contents)
  {
    return contents.Select(sides.ScaleToHold).DefaultIfEmpty(0).Max();
  }

  /// <summary>The area between straight up and a direction, clockwise. A full turn gives the whole area.</summary>
  public double AreaUpTo(double angle)
  {
    if (angle >= FullTurn)
    {
      return Area;
    }

    int next = 0;
    while (next < cornerAngles.Count && cornerAngles[next] <= angle)
    {
      next++;
    }

    Point edge = SpotAtDepth(angle, 0);
    if (next == 0)
    {
      return TriangleArea(SpotAtDepth(0, 0), edge);
    }

    return cornerAreas[next - 1] + TriangleArea(Corners[next - 1], edge);
  }

  private static IReadOnlyList<Point> StartingAtTheTop(IReadOnlyList<Point> corners)
  {
    int first = Enumerable.Range(0, corners.Count).MinBy(index => AngleOf(corners[index]));

    return corners.Skip(first).Concat(corners.Take(first)).ToList();
  }

  // For each corner, the area from straight up to it, then the whole area.
  private static IReadOnlyList<double> AreasUpToCorners(IReadOnlyList<Point> corners)
  {
    Point top = TopBetween(corners[^1], corners[0]);
    List<double> areas = new List<double>();
    double area = TriangleArea(top, corners[0]);
    areas.Add(area);
    for (int index = 1; index < corners.Count; index++)
    {
      area += TriangleArea(corners[index - 1], corners[index]);
      areas.Add(area);
    }

    areas.Add(area + TriangleArea(corners[^1], top));

    return areas;
  }

  // Where the side between the last corner and the first crosses straight up.
  private static Point TopBetween(Point last, Point first)
  {
    if (first.X == last.X)
    {
      return first;
    }

    double along = -last.X / (first.X - last.X);

    return new Point(0, last.Y + (along * (first.Y - last.Y)));
  }

  private static double TriangleArea(Point first, Point second)
  {
    return Math.Abs((first.X * second.Y) - (first.Y * second.X)) / 2;
  }
}
