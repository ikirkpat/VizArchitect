using Avalonia;
using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class TabStripLayoutTests
{
  [Fact]
  public void TabRects_FewTabs_AreFullWidthSideBySide()
  {
    // Given
    double width = 1000;

    // When
    IReadOnlyList<Rect> tabs = TabStripLayout.TabRects(2, width);

    // Then
    Assert.Equal(new Rect(0, 0, TabStripLayout.MaxTabWidth, TabStripLayout.Height), tabs[0]);
    Assert.Equal(new Rect(TabStripLayout.MaxTabWidth, 0, TabStripLayout.MaxTabWidth, TabStripLayout.Height), tabs[1]);
  }

  [Fact]
  public void TabRects_ManyTabs_ShrinkToLeaveRoomForPlus()
  {
    // Given
    double width = 432;

    // When
    IReadOnlyList<Rect> tabs = TabStripLayout.TabRects(4, width);

    // Then
    Assert.All(tabs, tab => Assert.Equal(100, tab.Width));
    Rect plus = TabStripLayout.PlusRect(4, width);
    Assert.Equal(400, plus.X);
  }

  [Fact]
  public void TabRects_TooManyToFit_StopAtTheNarrowestWidth()
  {
    // Given
    double width = 100;

    // When
    IReadOnlyList<Rect> tabs = TabStripLayout.TabRects(10, width);

    // Then
    Assert.All(tabs, tab => Assert.Equal(TabStripLayout.MinTabWidth, tab.Width));
  }

  [Fact]
  public void PlusRect_FollowsTheLastTab()
  {
    // Given
    double width = 1000;

    // When
    Rect plus = TabStripLayout.PlusRect(1, width);

    // Then
    Assert.Equal(new Rect(TabStripLayout.MaxTabWidth, 0, TabStripLayout.PlusWidth, TabStripLayout.Height), plus);
  }

  [Fact]
  public void CloseRect_IsAtTheRightOfTheTab()
  {
    // Given
    Rect tab = new Rect(100, 0, 200, TabStripLayout.Height);

    // When
    Rect close = TabStripLayout.CloseRect(tab);

    // Then
    Assert.True(tab.Contains(close));
    double expectedRight = tab.Right - TabStripLayout.Padding;
    Assert.Equal(expectedRight, close.Right);
    Assert.Equal(tab.Center.Y, close.Center.Y);
  }

  [Fact]
  public void TabAt_FindsTheTabUnderAPoint()
  {
    // Given
    IReadOnlyList<Rect> tabs = TabStripLayout.TabRects(3, 1000);
    Point insideSecondTab = new Point(TabStripLayout.MaxTabWidth + 5, 10);

    // When
    int? index = TabStripLayout.TabAt(tabs, insideSecondTab);

    // Then
    Assert.Equal(1, index);
  }
}
