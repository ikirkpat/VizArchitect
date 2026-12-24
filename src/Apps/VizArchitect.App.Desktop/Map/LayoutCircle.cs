using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The room something needs in a region, as a circle, so it needs the same room however the region is
/// turned.
/// </summary>
/// <param name="Center">The middle of the circle.</param>
/// <param name="Radius">How far it reaches; 0 for a single spot.</param>
public readonly record struct LayoutCircle(Point Center, double Radius)
{
  /// <summary>Whether two circles overlap. Circles that only touch don't.</summary>
  public bool Overlaps(LayoutCircle other)
  {
    double distance = Point.Distance(Center, other.Center);

    return distance < Radius + other.Radius - RegionGeometry.Tolerance;
  }
}
