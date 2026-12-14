using Avalonia;
using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class TabDetachRuleTests
{
  private static readonly PixelRect Bar = new PixelRect(0, 0, 800, 32);

  [Fact]
  public void IsDetached_UnderFiveMillimetres_IsFalse()
  {
    // When
    bool isDetached = TabDetachRule.IsDetached(new PixelPoint(300, 32 + 15), Bar, 1);

    // Then
    Assert.False(isDetached);
  }

  [Fact]
  public void IsDetached_PastFiveMillimetres_IsTrue()
  {
    // When
    bool isDetached = TabDetachRule.IsDetached(new PixelPoint(300, 32 + 25), Bar, 1);

    // Then
    Assert.True(isDetached);
  }

  [Fact]
  public void IsDetached_ScalesWithRenderScaling()
  {
    // When
    bool isDetachedAtOne = TabDetachRule.IsDetached(new PixelPoint(300, 32 + 25), Bar, 1);
    bool isDetachedAtTwo = TabDetachRule.IsDetached(new PixelPoint(300, 32 + 25), Bar, 2);

    // Then
    Assert.True(isDetachedAtOne);
    Assert.False(isDetachedAtTwo);
  }

  [Fact]
  public void IsDetached_AlongTheBar_IsFalse()
  {
    // When
    bool isDetached = TabDetachRule.IsDetached(new PixelPoint(790, 16), Bar, 1);

    // Then
    Assert.False(isDetached);
  }
}
