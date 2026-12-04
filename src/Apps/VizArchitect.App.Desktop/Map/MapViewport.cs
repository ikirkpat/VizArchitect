using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// How the map is shown on screen: how far it's zoomed and how far it's panned. A screen point is
/// a map point times <see cref="Zoom"/>, plus <see cref="Pan"/>.
/// </summary>
public sealed class MapViewport
{
  /// <summary>The most the map can be zoomed in.</summary>
  public const double ClosestZoom = 4;

  /// <summary>
  /// The most the map can be zoomed out: far enough to fit even a very large level on screen, while
  /// never reaching zero.
  /// </summary>
  public const double FarthestZoom = 0.005;

  /// <summary>The gap, in screen pixels, <see cref="FitTo"/> leaves around the content.</summary>
  public const double FitMargin = 24;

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
  /// The zoom and pan now, as plain numbers a view model can keep.
  /// </summary>
  public MapViewSpot SpotOf() => new MapViewSpot(Zoom, Pan.X, Pan.Y);

  /// <summary>
  /// Zooms and pans to a view kept earlier. Stops at <see cref="ClosestZoom"/> and
  /// <see cref="FarthestZoom"/>.
  /// </summary>
  public void MoveTo(MapViewSpot spot)
  {
    Zoom = Math.Clamp(spot.Zoom, FarthestZoom, ClosestZoom);
    Pan = new Vector(spot.PanX, spot.PanY);
  }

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
  /// Zooms and pans so <paramref name="content"/>, in map units, is all in view and centred in a
  /// view of <paramref name="viewSize"/>, with <see cref="FitMargin"/> around it. Never zooms in past
  /// the starting zoom, nor out past <see cref="FarthestZoom"/>.
  /// </summary>
  public void FitTo(Rect content, Size viewSize)
  {
    double roomWide = Math.Max(viewSize.Width - (2 * FitMargin), 1);
    double roomHigh = Math.Max(viewSize.Height - (2 * FitMargin), 1);
    double zoomToFitWidth = roomWide / Math.Max(content.Width, 1);
    double zoomToFitHeight = roomHigh / Math.Max(content.Height, 1);
    double wantedZoom = Math.Min(Math.Min(zoomToFitWidth, zoomToFitHeight), StartingZoom);

    Zoom = Math.Max(wantedZoom, FarthestZoom);
    Point viewCenter = new Point(viewSize.Width / 2, viewSize.Height / 2);
    Pan = viewCenter - (content.Center * Zoom);
  }

  /// <summary>
  /// Pans so a map point is in the middle of a view of this size, keeping the zoom.
  /// </summary>
  public void CenterOn(Point mapPoint, Size viewSize)
  {
    Point viewCenter = new Point(viewSize.Width / 2, viewSize.Height / 2);
    Pan = viewCenter - (mapPoint * Zoom);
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
