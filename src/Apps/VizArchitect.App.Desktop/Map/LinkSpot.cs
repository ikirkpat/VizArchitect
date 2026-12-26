using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// What a line starts or ends at: a box, or a region with its own outline.
/// </summary>
public readonly record struct LinkSpot
{
  private readonly Rect bounds;
  private readonly RegionOutline? outline;

  private LinkSpot(Rect bounds, RegionOutline? outline)
  {
    this.bounds = bounds;
    this.outline = outline;
  }

  /// <summary>A box, or a region's name as if it were one.</summary>
  public static LinkSpot ForBox(Rect box) => new LinkSpot(box, null);

  /// <summary>A region.</summary>
  /// <param name="outline">Its outline.</param>
  /// <param name="name">Where its name is.</param>
  public static LinkSpot ForRegion(RegionOutline outline, Rect name) => new LinkSpot(name, outline);

  /// <summary>
  /// The middle a line heads for: a box's or whole region's center, or a spot well inside a slice.
  /// </summary>
  public Point Center
  {
    get
    {
      if (outline is null)
      {
        return bounds.Center;
      }

      return outline.IsWhole ? outline.Pose.Center : outline.NameSpot;
    }
  }

  /// <summary>
  /// Whether this and another are layers around the same center, so a line between their outlines
  /// would have nowhere to go.
  /// </summary>
  public bool SharesCenterWith(LinkSpot other)
  {
    bool areBothRegions = outline is not null && other.outline is not null;

    return areBothRegions && Point.Distance(Center, other.Center) <= RegionGeometry.Tolerance;
  }

  /// <summary>The spot of its name alone, for a line that runs between names.</summary>
  public LinkSpot NameOnly() => ForBox(bounds);

  /// <summary>
  /// Where a line toward a spot leaves it.
  /// </summary>
  /// <param name="sideways">How far the line is moved sideways from <see cref="Center"/>.</param>
  /// <param name="towards">The spot it heads for, moved sideways too.</param>
  public Point EdgeTowards(Vector sideways, Point towards)
  {
    if (outline is not null)
    {
      return outline.EdgeToward(towards, sideways);
    }

    return EdgeOfBox(bounds.Center + sideways, towards);
  }

  // Where the ray from the box's center towards a point leaves the box.
  private Point EdgeOfBox(Point center, Point towards)
  {
    Vector direction = towards - center;
    if (direction.X == 0 && direction.Y == 0)
    {
      return center;
    }

    double scaleX = ScaleToReach(bounds.Width / 2, direction.X);
    double scaleY = ScaleToReach(bounds.Height / 2, direction.Y);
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
}
