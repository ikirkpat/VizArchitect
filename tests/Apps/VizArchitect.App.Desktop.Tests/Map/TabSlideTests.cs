using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class TabSlideTests
{
  private const int MaxSteps = 100;

  [Fact]
  public void Advance_MovesPartWayTowardTheSpot()
  {
    // Given
    TabSlide<string> slide = new TabSlide<string>();
    slide.Seed(new Dictionary<string, double> { ["orders"] = 0 });

    // When
    bool isMoving = slide.Advance(new Dictionary<string, double> { ["orders"] = 100 });

    // Then
    Assert.True(isMoving);
    double expectedLeft = 100 * TabSlide<string>.StepShare;
    double left = slide.LeftOf("orders", 100);
    Assert.Equal(expectedLeft, left, 3);
  }

  [Fact]
  public void Advance_UntilLanded_StopsOnTheSpot()
  {
    // Given
    TabSlide<string> slide = new TabSlide<string>();
    slide.Seed(new Dictionary<string, double> { ["orders"] = 0 });
    Dictionary<string, double> spots = new Dictionary<string, double> { ["orders"] = 100 };

    // When
    int steps = 0;
    while (slide.Advance(spots) && steps < MaxSteps)
    {
      steps++;
    }

    // Then
    Assert.True(steps < MaxSteps);
    Assert.Equal(100, slide.LeftOf("orders", 100));
  }

  [Fact]
  public void LeftOf_TabNotSeen_IsItsSpot()
  {
    // Given
    TabSlide<string> slide = new TabSlide<string>();

    // When
    double left = slide.LeftOf("billing", 40);

    // Then
    Assert.Equal(40, left);
  }
}
