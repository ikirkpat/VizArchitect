using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Tests.Map;

public class MapViewportTests
{
  [Fact]
  public void ToMapPoint_AtTheStartingView_IsTheSamePoint()
  {
    // Given
    MapViewport viewport = new MapViewport();
    Point screenPoint = new Point(120, 45);

    // When
    Point mapPoint = viewport.ToMapPoint(screenPoint);

    // Then
    Assert.Equal(screenPoint, mapPoint);
  }

  [Fact]
  public void ToScreenPoint_AtTheStartingView_IsTheSamePoint()
  {
    // Given
    MapViewport viewport = new MapViewport();
    Point mapPoint = new Point(80, 30);

    // When
    Point screenPoint = viewport.ToScreenPoint(mapPoint);

    // Then
    Assert.Equal(mapPoint, screenPoint);
  }

  [Fact]
  public void StartingView_IsZoomOneAndNoPan()
  {
    // Given
    MapViewport viewport = new MapViewport();

    // When
    double zoom = viewport.Zoom;
    Vector pan = viewport.Pan;

    // Then
    Assert.Equal(1, zoom);
    Assert.Equal(new Vector(0, 0), pan);
  }

  [Fact]
  public void SpotOf_ThenMoveTo_GivesTheSameZoomAndPan()
  {
    // Given
    MapViewport viewport = new MapViewport();
    viewport.ZoomAt(new Point(100, 80), 3);
    viewport.PanBy(new Vector(30, -12));
    MapViewSpot spot = viewport.SpotOf();
    MapViewport other = new MapViewport();

    // When
    other.MoveTo(spot);

    // Then
    Assert.Equal(viewport.Zoom, other.Zoom);
    Assert.Equal(viewport.Pan, other.Pan);
  }

  [Fact]
  public void PanBy_MovesTheViewByTheScreenDistance()
  {
    // Given
    MapViewport viewport = new MapViewport();
    Point mapPoint = new Point(40, 40);
    Point screenPointBefore = viewport.ToScreenPoint(mapPoint);
    Vector drag = new Vector(30, -12);

    // When
    viewport.PanBy(drag);

    // Then
    Point screenPointAfter = viewport.ToScreenPoint(mapPoint);
    Assert.Equal(screenPointBefore + drag, screenPointAfter);
  }

  [Fact]
  public void Reset_AfterPanning_GoesBackToNoPan()
  {
    // Given
    MapViewport viewport = new MapViewport();
    viewport.PanBy(new Vector(30, -10));

    // When
    viewport.Reset();

    // Then
    Assert.Equal(new Vector(0, 0), viewport.Pan);
  }

  [Fact]
  public void ZoomAt_KeepsTheMapPointUnderThePointerInPlace()
  {
    // Given
    MapViewport viewport = new MapViewport();
    viewport.PanBy(new Vector(15, 25));
    Point pointer = new Point(200, 120);
    Point mapPointUnderPointer = viewport.ToMapPoint(pointer);

    // When
    viewport.ZoomAt(pointer, 1);

    // Then
    Point stillUnderPointer = viewport.ToMapPoint(pointer);
    Assert.True(viewport.Zoom > 1);
    Assert.Equal(mapPointUnderPointer.X, stillUnderPointer.X, 6);
    Assert.Equal(mapPointUnderPointer.Y, stillUnderPointer.Y, 6);
  }

  [Fact]
  public void ZoomAt_StopsAtTheClosestAndFarthestLimits()
  {
    // Given
    MapViewport zoomedIn = new MapViewport();
    MapViewport zoomedOut = new MapViewport();
    Point pointer = new Point(100, 100);

    // When
    zoomedIn.ZoomAt(pointer, 100);
    zoomedOut.ZoomAt(pointer, -100);

    // Then
    Assert.Equal(MapViewport.ClosestZoom, zoomedIn.Zoom);
    Assert.Equal(MapViewport.FarthestZoom, zoomedOut.Zoom);
  }

  [Fact]
  public void ToScreenPoint_UndoesToMapPoint()
  {
    // Given
    MapViewport viewport = new MapViewport();
    viewport.ZoomAt(new Point(0, 0), 2);
    viewport.PanBy(new Vector(10, 20));
    Point screenPoint = new Point(120, 45);

    // When
    Point mapPoint = viewport.ToMapPoint(screenPoint);
    Point backOnScreen = viewport.ToScreenPoint(mapPoint);

    // Then
    Assert.Equal(screenPoint.X, backOnScreen.X, 6);
    Assert.Equal(screenPoint.Y, backOnScreen.Y, 6);
  }

  [Fact]
  public void Reset_AfterZooming_GoesBackToZoomOne()
  {
    // Given
    MapViewport viewport = new MapViewport();
    viewport.ZoomAt(new Point(50, 50), 2);

    // When
    viewport.Reset();

    // Then
    Assert.Equal(1, viewport.Zoom);
    Assert.Equal(new Vector(0, 0), viewport.Pan);
  }

  [Fact]
  public void FitTo_ContentSmallerThanTheView_CentersItAtTheStartingZoom()
  {
    // Given
    MapViewport viewport = new MapViewport();
    viewport.ZoomAt(new Point(0, 0), 3);
    Rect content = new Rect(100, 100, 200, 100);
    Size view = new Size(800, 600);

    // When
    viewport.FitTo(content, view);

    // Then
    Assert.Equal(1, viewport.Zoom);
    Assert.Equal(new Point(400, 300), viewport.ToScreenPoint(content.Center));
  }

  [Fact]
  public void CenterOn_PutsTheMapPointInTheMiddleOfTheView_AtTheSameZoom()
  {
    // Given
    MapViewport viewport = new MapViewport();
    viewport.ZoomAt(new Point(0, 0), 2);
    double zoom = viewport.Zoom;
    Size view = new Size(1000, 800);

    // When
    viewport.CenterOn(new Point(3000, -200), view);

    // Then
    Assert.Equal(zoom, viewport.Zoom);
    Assert.Equal(new Point(500, 400), viewport.ToScreenPoint(new Point(3000, -200)));
  }

  [Fact]
  public void FitTo_VeryLargeContent_ZoomsOutFarEnoughThatItAllShows()
  {
    // Given
    MapViewport viewport = new MapViewport();
    Rect content = new Rect(0, 0, 40000, 20000);
    Size view = new Size(1000, 800);

    // When
    viewport.FitTo(content, view);

    // Then
    Point topLeft = viewport.ToScreenPoint(content.TopLeft);
    Point bottomRight = viewport.ToScreenPoint(content.BottomRight);
    Assert.True(new Rect(view).Contains(topLeft));
    Assert.True(new Rect(view).Contains(bottomRight));
  }

  [Fact]
  public void FitTo_ContentLargerThanTheView_ZoomsOutSoItAllShowsWithAMargin()
  {
    // Given
    MapViewport viewport = new MapViewport();
    Rect content = new Rect(0, 0, 2000, 500);
    Size view = new Size(800, 600);

    // When
    viewport.FitTo(content, view);

    // Then
    Point topLeft = viewport.ToScreenPoint(content.TopLeft);
    Point bottomRight = viewport.ToScreenPoint(content.BottomRight);
    Assert.True(viewport.Zoom < 1);
    Assert.Equal(MapViewport.FitMargin, topLeft.X, 3);
    Assert.Equal(view.Width - MapViewport.FitMargin, bottomRight.X, 3);
    Assert.True(topLeft.Y > 0 && bottomRight.Y < view.Height);
  }
}
