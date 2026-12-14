using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class TabSlideTests
{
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
    Assert.Equal(100 * TabSlide<string>.StepShare, slide.LeftOf("orders", 100), 3);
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
    while (slide.Advance(spots) && steps < 100)
    {
      steps++;
    }

    // Then
    Assert.True(steps < 100);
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
