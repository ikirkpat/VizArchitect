using Avalonia;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The outline of a region on the map: one of the six shapes, solid or hollow, or a slice of one, cut
/// from its center. A part of a solid rectangle is a smaller rectangle instead. A hollow region's middle
/// isn't part of it. Angles within an outline are in degrees, clockwise from its own top, which turns with it.
/// </summary>
public sealed class RegionOutline
{
  private const double FullTurn = 360;
  private const double HalfTurn = 180;
  private const int RoundCorners = 96;

  // How far off a slice's cuts may be, in degrees and as a part of the whole area.
  private const double AngleTolerance = RegionGeometry.Tolerance / 10;
  private const double AreaTolerance = 0.0000001;

  private const double OctagonCorner = 0.41421356;

  // Each shape's corners, clockwise, filling the square from (-1, -1) to (1, 1).
  private static readonly IReadOnlyDictionary<RegionShape, IReadOnlyList<Point>> UnitCorners = new Dictionary<RegionShape, IReadOnlyList<Point>>
  {
    [RegionShape.Rectangle] = new[] { new Point(-1, -1), new Point(1, -1), new Point(1, 1), new Point(-1, 1) },
    [RegionShape.Circle] = RoundedCorners(),
    [RegionShape.Oval] = RoundedCorners(),
    [RegionShape.Triangle] = new[] { new Point(0, -1), new Point(1, 1), new Point(-1, 1) },
    [RegionShape.Hexagon] = new[] { new Point(-0.5, -1), new Point(0.5, -1), new Point(1, 0), new Point(0.5, 1), new Point(-0.5, 1), new Point(-1, 0) },
    [RegionShape.Octagon] = new[]
    {
      new Point(-OctagonCorner, -1),
      new Point(OctagonCorner, -1),
      new Point(1, -OctagonCorner),
      new Point(1, OctagonCorner),
      new Point(OctagonCorner, 1),
      new Point(-OctagonCorner, 1),
      new Point(-1, OctagonCorner),
      new Point(-1, -OctagonCorner),
    },
  };

  private readonly ConvexPolygon outer;
  private readonly ConvexPolygon? middle;

  // The directions of a slice's two cuts, from its center.
  private readonly Vector startCut;
  private readonly Vector endCut;
  private RegionOutline? inMiddle;
  private double middleTurn;

  private RegionOutline(RegionShape shape, Size size, RegionPose pose, ConvexPolygon outer, ConvexPolygon? middle, double start, double sweep)
  {
    Shape = shape;
    Size = size;
    Pose = pose;
    this.outer = outer;
    this.middle = middle;
    Start = start;
    Sweep = sweep;
    startCut = (Vector)ConvexPolygon.SpotToward(start, 1);
    endCut = (Vector)ConvexPolygon.SpotToward(start + sweep, 1);
  }

  /// <summary>The shape; for a slice, the shape it's cut from.</summary>
  public RegionShape Shape { get; }

  /// <summary>The width and height before it's turned; for a slice, those of the shape it's cut from.</summary>
  public Size Size { get; }

  /// <summary>Its center and how it's turned; for a slice, those of the shape it's cut from.</summary>
  public RegionPose Pose { get; }

  /// <summary>The angle a slice starts at; 0 for a whole outline.</summary>
  public double Start { get; }

  /// <summary>The angle a slice covers; 360 for a whole outline.</summary>
  public double Sweep { get; }

  /// <summary>Whether it has a middle that isn't part of it.</summary>
  public bool IsHollow => middle is not null;

  /// <summary>The outline of its middle, on the map; null when it's solid.</summary>
  public RegionOutline? MiddleOutline => inMiddle?.At(new RegionPose(Pose.Center, Pose.Rotation + middleTurn));

  /// <summary>Whether it's a solid rectangle, whose parts are smaller rectangles instead of slices.</summary>
  public bool IsSolidRectangle => Shape == RegionShape.Rectangle && IsWhole && !IsHollow;

  /// <summary>Whether it goes all the way around its center.</summary>
  public bool IsWhole => Sweep >= FullTurn;

  /// <summary>The area it covers, without its middle.</summary>
  public double Area => AreaUpTo(Start + Sweep) - AreaUpTo(Start);

  /// <summary>The area it covers, with its part of the middle.</summary>
  public double AreaWithMiddle => outer.AreaUpTo(Start + Sweep) - outer.AreaUpTo(Start);

  /// <summary>
  /// A spot well inside it: the center of a whole solid outline, the band above the middle of a hollow
  /// one, and the heart of a slice.
  /// </summary>
  public Point NameSpot => ToMap(LocalNameSpot());

  /// <summary>
  /// Makes a solid outline. A circle is as wide as the larger of the width and height.
  /// </summary>
  public static RegionOutline ForShape(RegionShape shape, Size size, Point center, double rotation)
  {
    Size shapeSize = SizeFor(shape, size);
    List<Point> corners = UnitCorners[shape]
      .Select(corner => new Point(corner.X * shapeSize.Width / 2, corner.Y * shapeSize.Height / 2))
      .ToList();

    return new RegionOutline(shape, shapeSize, new RegionPose(center, rotation), new ConvexPolygon(corners), null, 0, FullTurn);
  }

  /// <summary>
  /// The smallest size, about as wide for its height as the contents, at which a shape centered on
  /// (0, 0) holds them all.
  /// </summary>
  public static Size SmallestAround(RegionShape shape, IReadOnlyList<LayoutCircle> contents)
  {
    if (contents.Count == 0)
    {
      return new Size(0, 0);
    }

    double width = 2 * contents.Max(circle => Math.Abs(circle.Center.X) + circle.Radius);
    double height = 2 * contents.Max(circle => Math.Abs(circle.Center.Y) + circle.Radius);
    RegionOutline fitted = ForShape(shape, new Size(width, height), new Point(0, 0), 0);

    return fitted.Size * fitted.outer.ScaleToHold(contents);
  }

  /// <summary>
  /// The size at which a shape centered on (0, 0) holds all of the contents, starting from a given size. A
  /// rectangle grows only the way it has to; other shapes keep their proportions.
  /// </summary>
  public static Size GrownToHold(RegionShape shape, Size size, IReadOnlyList<LayoutCircle> contents)
  {
    if (shape == RegionShape.Rectangle)
    {
      Size smallest = SmallestAround(shape, contents);
      double width = Math.Max(size.Width, smallest.Width);
      double height = Math.Max(size.Height, smallest.Height);

      return new Size(width, height);
    }

    RegionOutline outline = ForShape(shape, size, new Point(0, 0), 0);
    double scale = outline.outer.ScaleToHold(contents);

    return outline.Size * Math.Max(1, scale);
  }

  /// <summary>
  /// The same outline with a middle that has another one's shape, size and angle, around the same center.
  /// </summary>
  public RegionOutline WithMiddle(RegionOutline inner)
  {
    double turned = inner.Pose.Rotation - Pose.Rotation;
    List<Point> corners = inner.outer.Corners
      .Select(corner => RegionGeometry.Turn(corner, new Point(0, 0), turned))
      .ToList();

    return new RegionOutline(Shape, Size, Pose, outer, new ConvexPolygon(corners), Start, Sweep) { inMiddle = inner, middleTurn = turned };
  }

  /// <summary>
  /// The part of it that starts this much area in from where it starts, cut from its center, clockwise, and
  /// covers this much.
  /// </summary>
  public RegionOutline SliceOf(double areaBefore, double area)
  {
    double start = AngleAfter(areaBefore);
    double end = AngleAfter(areaBefore + area);

    return new RegionOutline(Shape, Size, Pose, outer, middle, start, end - start) { inMiddle = inMiddle, middleTurn = middleTurn };
  }

  /// <summary>
  /// The smaller rectangle that covers a part of a rectangle's height, all the way across. Parts are from 0 to 1.
  /// </summary>
  public RegionOutline RowOf(double start, double part)
  {
    Size size = new Size(Size.Width, Size.Height * part);
    Point center = new Point(0, Size.Height * (start + (part / 2) - 0.5));

    return ForShape(RegionShape.Rectangle, size, ToMap(center), Pose.Rotation);
  }

  /// <summary>
  /// The smaller rectangle that covers a part of a rectangle's width, all the way down. Parts are from 0 to 1.
  /// </summary>
  public RegionOutline ColumnOf(double start, double part)
  {
    Size size = new Size(Size.Width * part, Size.Height);
    Point center = new Point(Size.Width * (start + (part / 2) - 0.5), 0);

    return ForShape(RegionShape.Rectangle, size, ToMap(center), Pose.Rotation);
  }

  /// <summary>How far across (x) and down (y) it a map spot is, from 0 to 1.</summary>
  public Point PartsBefore(Point spot)
  {
    Point local = SpotWithin(spot);
    double across = Math.Clamp((local.X / Size.Width) + 0.5, 0, 1);
    double down = Math.Clamp((local.Y / Size.Height) + 0.5, 0, 1);

    return new Point(across, down);
  }

  /// <summary>The same outline somewhere else.</summary>
  public RegionOutline At(RegionPose pose)
  {
    return new RegionOutline(Shape, Size, pose, outer, middle, Start, Sweep) { inMiddle = inMiddle, middleTurn = middleTurn };
  }

  /// <summary>Whether a map spot is in it. Its middle isn't.</summary>
  public bool Contains(Point spot) => DepthAt(spot) >= 0;

  /// <summary>Whether all of a circle on the map is in it.</summary>
  public bool Holds(LayoutCircle circle)
  {
    double least = circle.Radius - RegionGeometry.Tolerance;
    Point local = SpotWithin(circle.Center);
    bool isBetweenCuts = IsWhole || DepthBetweenCuts(local) >= least;

    return isBetweenCuts && outer.DepthOf(local) >= least && (middle is null || IsOutside(middle, local, least));
  }

  /// <summary>How far inside its nearest border a map spot is; less than 0 outside it.</summary>
  public double DepthAt(Point spot) => DepthOf(SpotWithin(spot));

  /// <summary>How far a map spot is from its outer edge, on either side of it; for a slice, that of the shape it's cut from.</summary>
  public double DistanceToOuterEdge(Point spot)
  {
    Point local = SpotWithin(spot);
    double depth = outer.DepthOf(local);

    return depth >= 0 ? depth : outer.DistanceTo(local);
  }

  /// <summary>A map spot measured from its center, along its own turned directions.</summary>
  public Point SpotWithin(Point spot)
  {
    Vector fromCenter = spot - Pose.Center;

    return RegionGeometry.Turn(new Point(fromCenter.X, fromCenter.Y), new Point(0, 0), -Pose.Rotation);
  }

  /// <summary>Where a cut at an angle starts and ends on the map: its middle's edge, or its center when it's solid, and its outer edge.</summary>
  public (Point Inner, Point Outer) CutAt(double angle)
  {
    Point inner = middle?.SpotAtDepth(angle, 0) ?? new Point(0, 0);

    return (ToMap(inner), SpotAtDepth(angle, 0));
  }

  /// <summary>Whether its band is at least this wide all the way around its middle. True when it's solid.</summary>
  public bool HasBandOf(double width)
  {
    return middle is null || NarrowestBand() >= width - RegionGeometry.Tolerance;
  }

  /// <summary>The width of its band where it's narrowest; 0 when it's solid.</summary>
  public double NarrowestBand()
  {
    if (middle is null)
    {
      return 0;
    }

    return middle.Corners.Min(outer.DepthOf);
  }

  /// <summary>The corners of its outer edge on the map, clockwise; for a slice, those of the shape it's cut from.</summary>
  public IReadOnlyList<Point> OuterCorners() => outer.Corners.Select(ToMap).ToList();

  /// <summary>
  /// The spot on its edge where a line from inside it toward a map spot leaves it.
  /// </summary>
  /// <param name="spot">The map spot.</param>
  /// <param name="sideways">How far from its middle the line starts, on the map; none by default.</param>
  public Point EdgeToward(Point spot, Vector sideways = default)
  {
    Point middleSpot = IsWhole ? new Point(0, 0) : LocalNameSpot();
    Vector moved = (Vector)RegionGeometry.Turn((Point)sideways, new Point(0, 0), -Pose.Rotation);
    Point from = middleSpot + moved;
    Point to = SpotWithin(spot);
    double nearest = 0;
    foreach (IReadOnlyList<Point> loop in LocalEdges())
    {
      for (int index = 0; index < loop.Count; index++)
      {
        double? crossing = CrossingAlong(from, to, loop[index], loop[(index + 1) % loop.Count]);
        nearest = Math.Max(nearest, crossing ?? 0);
      }
    }

    return ToMap(from + ((to - from) * nearest));
  }

  /// <summary>
  /// The closed loops to draw on the map: its edge, then its middle's when it's whole and hollow. A slice
  /// is one loop.
  /// </summary>
  public IReadOnlyList<IReadOnlyList<Point>> Edges()
  {
    return LocalEdges()
      .Select(loop => (IReadOnlyList<Point>)loop.Select(ToMap).ToList())
      .ToList();
  }

  /// <summary>The spot at an angle that's this far inside its outer edge, on the map.</summary>
  public Point SpotAtDepth(double angle, double depth) => ToMap(outer.SpotAtDepth(angle, depth));

  /// <summary>The spots at some angles that are this far inside its outer edge, on the map.</summary>
  public IReadOnlyList<Point> SpotsAtDepth(IReadOnlyList<double> angles, double depth)
  {
    return outer.SpotsAtDepth(angles, depth).Select(ToMap).ToList();
  }

  /// <summary>How much of its area lies between its start and the direction of a map spot, clockwise.</summary>
  public double AreaBefore(Point spot)
  {
    double along = ConvexPolygon.AngleOf(SpotWithin(spot)) - Start;
    if (along < 0)
    {
      along += FullTurn;
    }

    double pastEnd = along - Sweep;
    double beforeStart = FullTurn - along;
    if (pastEnd > 0 && beforeStart < pastEnd)
    {
      return 0;
    }

    double angle = Start + Math.Min(along, Sweep);

    return AreaUpTo(angle) - AreaUpTo(Start);
  }

  private static Size SizeFor(RegionShape shape, Size size)
  {
    if (shape != RegionShape.Circle)
    {
      return size;
    }

    double across = Math.Max(size.Width, size.Height);

    return new Size(across, across);
  }

  private static IReadOnlyList<Point> RoundedCorners()
  {
    return Enumerable.Range(0, RoundCorners)
      .Select(index => ConvexPolygon.SpotToward(index * FullTurn / RoundCorners, 1))
      .ToList();
  }

  // How far along the way from one spot to another it crosses a side, from 0 to 1; null if it doesn't.
  private static double? CrossingAlong(Point from, Point to, Point sideStart, Point sideEnd)
  {
    Vector way = to - from;
    Vector side = sideEnd - sideStart;
    double turn = Vector.Cross(way, side);
    if (turn == 0)
    {
      return null;
    }

    Vector toSide = sideStart - from;
    double alongWay = Vector.Cross(toSide, side) / turn;
    double alongSide = Vector.Cross(toSide, way) / turn;
    bool isCrossed = alongWay is >= 0 and <= 1 && alongSide is >= 0 and <= 1;

    return isCrossed ? alongWay : null;
  }

  private Point ToMap(Point local)
  {
    Point turned = RegionGeometry.Turn(local, new Point(0, 0), Pose.Rotation);

    return new Point(Pose.Center.X + turned.X, Pose.Center.Y + turned.Y);
  }

  // How far inside its nearest border a spot is; less than 0 outside it.
  private double DepthOf(Point local)
  {
    double depth = outer.DepthOf(local);
    if (middle is not null)
    {
      double fromMiddle = middle.DistanceTo(local);
      double outsideMiddle = fromMiddle > 0 ? fromMiddle : -middle.DepthOf(local);
      depth = Math.Min(depth, outsideMiddle);
    }

    if (!IsWhole)
    {
      depth = Math.Min(depth, DepthBetweenCuts(local));
    }

    return depth;
  }

  // Whether a spot is at least this far outside a shape. It's at least as far as it's past any one side's line,
  // which nearly always settles it without the exact distance.
  private static bool IsOutside(ConvexPolygon polygon, Point local, double least)
  {
    double pastSide = -polygon.DepthOf(local);

    return pastSide >= least || (pastSide > 0 && polygon.DistanceTo(local) >= least);
  }

  // How far a spot is from the two cuts of a slice; less than 0 when it isn't between them.
  private double DepthBetweenCuts(Point local)
  {
    Vector spot = (Vector)local;
    double pastStart = Vector.Cross(startCut, spot);
    double beforeEnd = Vector.Cross(spot, endCut);
    bool isBetween = Sweep <= HalfTurn ? pastStart >= 0 && beforeEnd >= 0 : pastStart >= 0 || beforeEnd >= 0;
    double nearestCut = Math.Min(DistanceToCut(startCut, spot), DistanceToCut(endCut, spot));

    return isBetween ? nearestCut : -nearestCut;
  }

  // A cut starts at the center, so that's the nearest spot on it to everything behind it.
  private static double DistanceToCut(Vector cut, Vector spot)
  {
    return Vector.Dot(cut, spot) > 0 ? Math.Abs(Vector.Cross(cut, spot)) : spot.Length;
  }

  private double AreaUpTo(double angle)
  {
    double middleArea = middle?.AreaUpTo(angle) ?? 0;

    return outer.AreaUpTo(angle) - middleArea;
  }

  // The angle where this much area has gone by since the start. Each guess is where a straight line between the
  // areas at both ends puts it, and halfway when that's slow. The area grows nearly evenly, so a few guesses do.
  private double AngleAfter(double area)
  {
    double startArea = AreaUpTo(Start);
    double low = Start;
    double high = Start + Sweep;
    double shortAtLow = area;
    double overAtHigh = AreaUpTo(high) - startArea - area;
    bool isHalving = false;
    while (high - low > AngleTolerance && overAtHigh > 0)
    {
      double part = isHalving ? 0.5 : shortAtLow / (shortAtLow + overAtHigh);
      double guess = low + ((high - low) * part);
      double over = AreaUpTo(guess) - startArea - area;
      double widthBefore = high - low;
      if (Math.Abs(over) <= outer.Area * AreaTolerance)
      {
        return guess;
      }

      if (over < 0)
      {
        low = guess;
        shortAtLow = -over;
      }
      else
      {
        high = guess;
        overAtHigh = over;
      }

      isHalving = !isHalving && high - low > widthBefore / 2;
    }

    return high;
  }

  private Point LocalNameSpot()
  {
    if (IsWhole && middle is null)
    {
      return new Point(0, 0);
    }

    double angle = IsWhole ? 0 : Start + (Sweep / 2);
    Vector edge = (Vector)outer.SpotAtDepth(angle, 0);
    Vector inner = middle is null ? default : (Vector)middle.SpotAtDepth(angle, 0);
    Vector halfway = (edge + inner) / 2;

    return new Point(halfway.X, halfway.Y);
  }

  private IReadOnlyList<IReadOnlyList<Point>> LocalEdges()
  {
    if (!IsWhole)
    {
      return new[] { SliceEdge() };
    }

    if (middle is null)
    {
      return new[] { outer.Corners };
    }

    return new[] { outer.Corners, middle.Corners };
  }

  // Along the outer edge clockwise, then back along the middle's, or to the center when it's solid.
  private IReadOnlyList<Point> SliceEdge()
  {
    List<Point> edge = EdgeBetweenCuts(outer);
    if (middle is null)
    {
      edge.Add(new Point(0, 0));

      return edge;
    }

    List<Point> back = EdgeBetweenCuts(middle);
    back.Reverse();
    edge.AddRange(back);

    return edge;
  }

  private List<Point> EdgeBetweenCuts(ConvexPolygon polygon)
  {
    double end = Start + Sweep;
    List<Point> edge = new List<Point> { polygon.SpotAtDepth(Start, 0) };
    edge.AddRange(polygon.Corners.Where(corner => ConvexPolygon.AngleOf(corner) > Start && ConvexPolygon.AngleOf(corner) < end));
    edge.Add(polygon.SpotAtDepth(end, 0));

    return edge;
  }
}
