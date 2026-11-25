using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// How the map is shown on screen: how far it's zoomed and how far it's panned. A screen point is
/// a map point times <see cref="Zoom"/>, plus <see cref="Pan"/>.
/// </summary>
public sealed class MapViewport
{
  /// <summary>The most the map can be zoomed in.</summary>
  public const double ClosestZoom = 4;

  /// <summary>The most the map can be zoomed out.</summary>
  public const double FarthestZoom = 0.25;

  private const double StartingZoom = 1;
  private const double ZoomFactorPerStep = 1.2;

  /// <summary>
  /// How many screen pixels one map unit takes.
  /// </summary>
  public double Zoom { get; private set; } = StartingZoom;

  /// <summary>
  /// Where the map's origin is on screen, in screen pixels.
  /// </summary>
  public Vector Pan { get; private set; }

  /// <summary>
  /// The transform that draws map units on screen.
  /// </summary>
  public Matrix Transform => Matrix.CreateScale(Zoom, Zoom) * Matrix.CreateTranslation(Pan);

  /// <summary>
  /// The map point shown at a screen point.
  /// </summary>
  public Point ToMapPoint(Point screenPoint) => (screenPoint - Pan) / Zoom;

  /// <summary>
  /// Where a map point is shown on screen.
  /// </summary>
  public Point ToScreenPoint(Point mapPoint) => (mapPoint * Zoom) + Pan;

  /// <summary>
  /// Moves the view by a distance on screen, as when the user drags the map.
  /// </summary>
  public void PanBy(Vector screenDistance)
  {
    Pan += screenDistance;
  }

  /// <summary>
  /// Zooms in (positive steps) or out (negative steps), keeping the map point under
  /// <paramref name="screenPoint"/> where it is on screen. Stops at <see cref="ClosestZoom"/> and
  /// <see cref="FarthestZoom"/>.
  /// </summary>
  public void ZoomAt(Point screenPoint, double steps)
  {
    Point mapPointUnderPointer = ToMapPoint(screenPoint);
    double wantedZoom = Zoom * Math.Pow(ZoomFactorPerStep, steps);

    Zoom = Math.Clamp(wantedZoom, FarthestZoom, ClosestZoom);
    Pan = screenPoint - (mapPointUnderPointer * Zoom);
  }

  /// <summary>
  /// Goes back to the starting view: no zoom and no pan.
  /// </summary>
  public void Reset()
  {
    Zoom = StartingZoom;
    Pan = new Vector(0, 0);
  }
}
