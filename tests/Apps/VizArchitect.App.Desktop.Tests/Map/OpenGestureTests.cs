using Avalonia.Input;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Tests.Map;

public class OpenGestureTests
{
  [Fact]
  public void WayOf_DoubleClick_IsInPlace()
  {
    // Given
    int clickCount = 2;

    // When
    OpenWay? way = OpenGesture.WayOf(MouseButton.Left, KeyModifiers.None, clickCount, false);

    // Then
    Assert.Equal(OpenWay.InPlace, way);
  }

  [Fact]
  public void WayOf_SingleClickOnMap_OpensNothing()
  {
    // Given
    int clickCount = 1;

    // When
    OpenWay? way = OpenGesture.WayOf(MouseButton.Left, KeyModifiers.Control, clickCount, false);

    // Then
    Assert.Null(way);
  }

  [Fact]
  public void WayOf_MiddleClick_IsNewTabBehind()
  {
    // Given
    int clickCount = 1;

    // When
    OpenWay? way = OpenGesture.WayOf(MouseButton.Middle, KeyModifiers.None, clickCount, false);

    // Then
    Assert.Equal(OpenWay.NewTabBehind, way);
  }

  [Fact]
  public void WayOf_CtrlDoubleClick_IsNewTabInFront()
  {
    // Given
    int clickCount = 2;

    // When
    OpenWay? way = OpenGesture.WayOf(MouseButton.Left, KeyModifiers.Control, clickCount, false);

    // Then
    Assert.Equal(OpenWay.NewTabInFront, way);
  }

  [Fact]
  public void WayOf_CtrlShiftDoubleClick_IsNewWindow()
  {
    // Given
    int clickCount = 2;

    // When
    OpenWay? way = OpenGesture.WayOf(MouseButton.Left, KeyModifiers.Control | KeyModifiers.Shift, clickCount, false);

    // Then
    Assert.Equal(OpenWay.NewWindow, way);
  }

  [Fact]
  public void WayOf_CtrlSingleClickInList_IsNewTabInFront()
  {
    // Given
    int clickCount = 1;

    // When
    OpenWay? way = OpenGesture.WayOf(MouseButton.Left, KeyModifiers.Control, clickCount, true);

    // Then
    Assert.Equal(OpenWay.NewTabInFront, way);
  }

  [Fact]
  public void WayOf_RightClick_OpensNothing()
  {
    // Given
    int clickCount = 1;

    // When
    OpenWay? way = OpenGesture.WayOf(MouseButton.Right, KeyModifiers.None, clickCount, true);

    // Then
    Assert.Null(way);
  }
}
