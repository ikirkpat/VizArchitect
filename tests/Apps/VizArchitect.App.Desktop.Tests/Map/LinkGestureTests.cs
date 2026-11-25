using Avalonia;
using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class LinkGestureTests
{
  [Fact]
  public void PressOnIconThenMovePastThreshold_IsDragMode_ReleaseActivates()
  {
    // Given
    LinkGesture gesture = new LinkGesture();
    gesture.PressOnIcon(new Point(10, 10));

    // When
    gesture.Move(new Point(40, 10));
    LinkGestureResult release = gesture.Release();

    // Then
    Assert.Equal(LinkGestureStep.Activate, release.Step);
    Assert.False(gesture.IsActive);
  }

  [Fact]
  public void PressOnIconThenReleaseWithoutMoving_IsClickMode_NextPressAndReleaseActivates()
  {
    // Given
    LinkGesture gesture = new LinkGesture();
    gesture.PressOnIcon(new Point(10, 10));
    LinkGestureResult firstRelease = gesture.Release();

    // When
    gesture.Move(new Point(200, 80));
    gesture.Press(new Point(200, 80));
    LinkGestureResult secondRelease = gesture.Release();

    // Then
    Assert.Equal(LinkGestureStep.None, firstRelease.Step);
    Assert.Equal(LinkGestureStep.Activate, secondRelease.Step);
    Assert.False(gesture.IsActive);
  }

  [Fact]
  public void ClickMode_PressOnEmptyThenDragPastThreshold_Pans()
  {
    // Given
    LinkGesture gesture = new LinkGesture();
    gesture.PressOnIcon(new Point(10, 10));
    gesture.Release();
    gesture.Press(new Point(100, 100));

    // When
    LinkGestureResult firstMove = gesture.Move(new Point(120, 100));
    LinkGestureResult secondMove = gesture.Move(new Point(130, 105));
    LinkGestureResult release = gesture.Release();

    // Then
    Assert.Equal(LinkGestureStep.Pan, firstMove.Step);
    Assert.Equal(new Vector(20, 0), firstMove.PanBy);
    Assert.Equal(new Vector(10, 5), secondMove.PanBy);
    Assert.Equal(LinkGestureStep.None, release.Step);
    Assert.True(gesture.IsActive);
  }
}
