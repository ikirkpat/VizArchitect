using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Turns places within regions into places on the map, and back. Angles are in degrees, clockwise.
/// </summary>
public static class RegionGeometry
{
  /// <summary>How far off a place may be, in map units, and still count as the same.</summary>
  public const double Tolerance = 0.001;

  /// <summary>
  /// Works out where a region is on the map. A nested region's center is measured from the center of
  /// the region around it, along that region's own turned directions.
  /// </summary>
  /// <param name="region">The region, within the innermost of <paramref name="parents"/>.</param>
  /// <param name="parents">The regions around it, outermost first.</param>
  public static RegionPose PlaceOnMap(RegionPose region, IReadOnlyList<RegionPose> parents)
  {
    RegionPose around = new RegionPose(new Point(0, 0), 0);
    foreach (RegionPose parent in parents)
    {
      around = PlaceWithin(parent, around);
    }

    return PlaceWithin(region, around);
  }

  /// <summary>
  /// Works out a map spot's offset from the center of the innermost of <paramref name="parents"/>
  /// (outermost first), as it's saved.
  /// </summary>
  public static Point OffsetFrom(Point mapSpot, IReadOnlyList<RegionPose> parents)
  {
    Point offset = mapSpot;
    foreach (RegionPose parent in parents)
    {
      Vector fromCenter = offset - parent.Center;
      offset = Turn(new Point(fromCenter.X, fromCenter.Y), new Point(0, 0), -parent.Rotation);
    }

    return offset;
  }

  /// <summary>Turns a spot around a center.</summary>
  public static Point Turn(Point spot, Point center, double degrees)
  {
    if (degrees == 0)
    {
      return spot;
    }

    double radians = degrees * Math.PI / 180;
    double cosine = Math.Cos(radians);
    double sine = Math.Sin(radians);
    Vector fromCenter = spot - center;
    double x = (fromCenter.X * cosine) - (fromCenter.Y * sine);
    double y = (fromCenter.X * sine) + (fromCenter.Y * cosine);

    return new Point(center.X + x, center.Y + y);
  }

  private static RegionPose PlaceWithin(RegionPose region, RegionPose around)
  {
    Point turned = Turn(region.Center, new Point(0, 0), around.Rotation);
    Point center = new Point(around.Center.X + turned.X, around.Center.Y + turned.Y);

    return new RegionPose(center, around.Rotation + region.Rotation);
  }
}
