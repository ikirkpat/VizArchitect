using Avalonia.Media;
using VizArchitect.App.Desktop.Map;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Map;

public class RegionTonesTests
{
  private const double LeastContrast = 4.5;

  [Theory]
  [InlineData("#FFFFFF")]
  [InlineData("#000000")]
  [InlineData("#F8BBD0")]
  [InlineData("#FFFF00")]
  [InlineData("#00FF00")]
  [InlineData("#1565C0")]
  public void BorderOnFill_AlwaysHasAContrastOfAtLeastFourAndAHalf(string picked)
  {
    // Given
    RegionColor color = RegionColor.Parse(picked);

    // When
    Color fill = RegionTones.FillOf(color);
    Color border = RegionTones.BorderOf(color);

    // Then
    Assert.True(ContrastOf(fill, border) >= LeastContrast);
  }

  [Fact]
  public void FillOf_IsOnlyAHintOfTheColor()
  {
    // Given
    RegionColor black = RegionColor.Parse("#000000");

    // When
    Color fill = RegionTones.FillOf(black);

    // Then
    Assert.Equal(Color.FromRgb(224, 224, 224), fill);
  }

  private static double ContrastOf(Color first, Color second)
  {
    double lighter = Math.Max(LuminanceOf(first), LuminanceOf(second));
    double darker = Math.Min(LuminanceOf(first), LuminanceOf(second));
    return (lighter + 0.05) / (darker + 0.05);
  }

  private static double LuminanceOf(Color color)
  {
    return (0.2126 * LinearOf(color.R)) + (0.7152 * LinearOf(color.G)) + (0.0722 * LinearOf(color.B));
  }

  private static double LinearOf(byte channel)
  {
    double share = channel / 255.0;
    return share <= 0.04045 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
  }
}
