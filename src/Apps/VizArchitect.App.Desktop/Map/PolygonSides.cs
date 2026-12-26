using System.Numerics;
using Avalonia;
using Vector = System.Numerics.Vector;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The sides of a <see cref="ConvexPolygon"/>. Laying out a region measures thousands of spots against every
/// side while it's dragged, so each measure takes several sides at a time, with <see cref="Vector{T}"/>.
/// </summary>
public sealed class PolygonSides
{
  // One number per side in each list, several to a vector. The last side is repeated to fill the last vector,
  // which changes no smallest or largest value.
  private readonly Vector<double>[] startX;
  private readonly Vector<double>[] startY;
  private readonly Vector<double>[] alongX;
  private readonly Vector<double>[] alongY;
  private readonly Vector<double>[] squaredLength;

  // The direction each side faces, and how far it is from (0, 0) that way.
  private readonly Vector<double>[] outwardX;
  private readonly Vector<double>[] outwardY;
  private readonly Vector<double>[] distance;

  /// <param name="corners">The polygon's corners in clockwise order.</param>
  public PolygonSides(IReadOnlyList<Point> corners)
  {
    List<Avalonia.Vector> along = corners.Select((corner, index) => (Avalonia.Vector)(corners[(index + 1) % corners.Count] - corner)).ToList();
    List<Avalonia.Vector> outward = along.Select(side => new Avalonia.Vector(side.Y, -side.X) / side.Length).ToList();

    startX = VectorsOf(corners.Select(start => start.X));
    startY = VectorsOf(corners.Select(start => start.Y));
    alongX = VectorsOf(along.Select(side => side.X));
    alongY = VectorsOf(along.Select(side => side.Y));
    squaredLength = VectorsOf(along.Select(side => side.SquaredLength));
    outwardX = VectorsOf(outward.Select(side => side.X));
    outwardY = VectorsOf(outward.Select(side => side.Y));
    distance = VectorsOf(outward.Zip(corners, (side, start) => (side.X * start.X) + (side.Y * start.Y)));
  }

  /// <summary>How far inside the nearest side's line a spot is; less than 0 when it's outside one.</summary>
  public double LeastDepthOf(Point spot)
  {
    Vector<double> least = new Vector<double>(double.PositiveInfinity);
    for (int index = 0; index < distance.Length; index++)
    {
      least = Vector.Min(least, DepthsAt(index, spot));
    }

    return LeastOf(least);
  }

  /// <summary>How far a spot outside the polygon is from the nearest side.</summary>
  public double LeastDistanceTo(Point spot)
  {
    Vector<double> none = new Vector<double>(double.PositiveInfinity);
    Vector<double> least = none;
    for (int index = 0; index < distance.Length; index++)
    {
      // Only a side the spot is on the far side of can be the nearest.
      Vector<long> isOutside = Vector.LessThan(DepthsAt(index, spot), Vector<double>.Zero);
      least = Vector.Min(least, Vector.ConditionalSelect(isOutside, SquaredDistancesAt(index, spot), none));
    }

    return Math.Sqrt(LeastOf(least));
  }

  /// <summary>
  /// How far a line from (0, 0) goes in a direction before it's this far inside a side; infinity when it never is.
  /// </summary>
  /// <param name="direction">The direction, as a spot 1 away from (0, 0).</param>
  /// <param name="depth">How far inside.</param>
  public double ReachAtDepth(Point direction, double depth)
  {
    Vector<double> none = new Vector<double>(double.PositiveInfinity);
    Vector<double> least = none;
    for (int index = 0; index < distance.Length; index++)
    {
      Vector<double> outwardness = OutwardnessAt(index, direction);
      Vector<double> reach = (distance[index] - new Vector<double>(depth)) / outwardness;
      Vector<long> isAhead = Vector.GreaterThan(outwardness, Vector<double>.Zero);
      least = Vector.Min(least, Vector.ConditionalSelect(isAhead, reach, none));
    }

    return LeastOf(least);
  }

  /// <summary>
  /// The same as <see cref="ReachAtDepth"/> for many directions at one depth, much faster: it divides once per
  /// side instead of once per side for each direction.
  /// </summary>
  public double[] ReachesAtDepth(IReadOnlyList<Point> directions, double depth)
  {
    Vector<double> inside = new Vector<double>(depth);
    bool isInsideEverySide = distance.All(sides => Vector.GreaterThanAll(sides, inside));
    Vector<double>[] perDepth = distance.Select(sides => Vector<double>.One / (sides - inside)).ToArray();
    double[] reaches = new double[directions.Count];
    for (int place = 0; place < reaches.Length; place++)
    {
      reaches[place] = isInsideEverySide ? ReachWith(perDepth, directions[place]) : ReachAtDepth(directions[place], depth);
    }

    return reaches;
  }

  // The nearest side is the one with the largest part per distance.
  private double ReachWith(Vector<double>[] perDepth, Point direction)
  {
    Vector<double> most = Vector<double>.Zero;
    for (int index = 0; index < distance.Length; index++)
    {
      most = Vector.Max(most, OutwardnessAt(index, direction) * perDepth[index]);
    }

    return 1 / LargestOf(most);
  }

  /// <summary>How many times bigger the polygon has to be to hold a circle; less than 1 when it could be smaller.</summary>
  public double ScaleToHold(LayoutCircle circle)
  {
    Vector<double> scale = Vector<double>.Zero;
    for (int index = 0; index < distance.Length; index++)
    {
      Vector<double> needed = OutwardnessAt(index, circle.Center) + new Vector<double>(circle.Radius);
      scale = Vector.Max(scale, needed / distance[index]);
    }

    return LargestOf(scale);
  }

  // How far a spot is from (0, 0) in the direction each side faces.
  private Vector<double> OutwardnessAt(int index, Point spot)
  {
    return (outwardX[index] * spot.X) + (outwardY[index] * spot.Y);
  }

  private Vector<double> DepthsAt(int index, Point spot) => distance[index] - OutwardnessAt(index, spot);

  private Vector<double> SquaredDistancesAt(int index, Point spot)
  {
    Vector<double> sideX = alongX[index];
    Vector<double> sideY = alongY[index];
    Vector<double> fromStartX = new Vector<double>(spot.X) - startX[index];
    Vector<double> fromStartY = new Vector<double>(spot.Y) - startY[index];
    Vector<double> position = ((fromStartX * sideX) + (fromStartY * sideY)) / squaredLength[index];
    Vector<double> clamped = Vector.Min(Vector.Max(position, Vector<double>.Zero), Vector<double>.One);
    Vector<double> awayX = fromStartX - (sideX * clamped);
    Vector<double> awayY = fromStartY - (sideY * clamped);

    return (awayX * awayX) + (awayY * awayY);
  }

  private static Vector<double>[] VectorsOf(IEnumerable<double> numbers)
  {
    return numbers.Chunk(Vector<double>.Count).Select(VectorOf).ToArray();
  }

  private static Vector<double> VectorOf(double[] numbers)
  {
    int missing = Vector<double>.Count - numbers.Length;

    return new Vector<double>(numbers.Concat(Enumerable.Repeat(numbers[^1], missing)).ToArray());
  }

  private static double LargestOf(Vector<double> values)
  {
    double largest = values[0];
    for (int lane = 1; lane < Vector<double>.Count; lane++)
    {
      largest = Math.Max(largest, values[lane]);
    }

    return largest;
  }

  private static double LeastOf(Vector<double> values)
  {
    double least = values[0];
    for (int lane = 1; lane < Vector<double>.Count; lane++)
    {
      least = Math.Min(least, values[lane]);
    }

    return least;
  }
}
