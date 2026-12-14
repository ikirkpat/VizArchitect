using Avalonia;
using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class TabDetachRuleTests
{
  private static readonly PixelRect Bar = new PixelRect(0, 0, 800, 32);

  [Fact]
  public void IsDetached_UnderFiveMillimetres_IsFalse()
  {
    // Given
    PixelPoint pointer = new PixelPoint(300, Bar.Bottom + 15);

    // When
    bool isDetached = TabDetachRule.IsDetached(pointer, Bar, 1);

    // Then
    Assert.False(isDetached);
  }

  [Fact]
  public void IsDetached_PastFiveMillimetres_IsTrue()
  {
    // Given
    PixelPoint pointer = new PixelPoint(300, Bar.Bottom + 25);

    // When
    bool isDetached = TabDetachRule.IsDetached(pointer, Bar, 1);

    // Then
    Assert.True(isDetached);
  }

  [Fact]
  public void IsDetached_ScalesWithRenderScaling()
  {
    // Given
    PixelPoint pointer = new PixelPoint(300, Bar.Bottom + 25);

    // When
    bool isDetachedAtOne = TabDetachRule.IsDetached(pointer, Bar, 1);
    bool isDetachedAtTwo = TabDetachRule.IsDetached(pointer, Bar, 2);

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
