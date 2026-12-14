using Avalonia;
using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class TabDropSpotTests
{
  private static readonly IReadOnlyList<Rect> ThreeTabs = new[]
  {
    new Rect(0, 0, 100, 32),
    new Rect(100, 0, 100, 32),
    new Rect(200, 0, 100, 32),
  };

  [Fact]
  public void IndexAt_FirstHalfOfTab_IsBeforeIt()
  {
    // When
    int index = TabDropSpot.IndexAt(ThreeTabs, 120);

    // Then
    Assert.Equal(1, index);
  }

  [Fact]
  public void IndexAt_SecondHalf_IsAfterIt()
  {
    // When
    int index = TabDropSpot.IndexAt(ThreeTabs, 180);

    // Then
    Assert.Equal(2, index);
  }

  [Fact]
  public void IndexAt_PastLastTab_IsEnd()
  {
    // When
    int index = TabDropSpot.IndexAt(ThreeTabs, 450);

    // Then
    Assert.Equal(3, index);
  }

  [Fact]
  public void IndexAt_BeforeFirstTab_IsStart()
  {
    // When
    int index = TabDropSpot.IndexAt(ThreeTabs, -20);

    // Then
    Assert.Equal(0, index);
  }
}
