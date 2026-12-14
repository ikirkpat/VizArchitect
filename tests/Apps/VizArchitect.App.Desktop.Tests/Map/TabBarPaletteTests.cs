using Avalonia.Media;
using Avalonia.Styling;
using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class TabBarPaletteTests
{
  [Fact]
  public void For_DarkTheme_IsDark()
  {
    // When
    TabBarPalette palette = TabBarPalette.For(ThemeVariant.Dark);

    // Then
    Assert.Same(TabBarPalette.Dark, palette);
  }

  [Fact]
  public void For_LightTheme_IsLight()
  {
    // When
    TabBarPalette palette = TabBarPalette.For(ThemeVariant.Light);

    // Then
    Assert.Same(TabBarPalette.Light, palette);
  }

  [Fact]
  public void Dark_TabsAreAShadeLighterThanTheBar()
  {
    // Given
    TabBarPalette palette = TabBarPalette.Dark;

    // When
    double bar = Brightness(palette.Bar);
    double tab = Brightness(palette.Tab);

    // Then
    Assert.True(tab > bar);
    Assert.True(tab - bar < 0.1);
  }

  [Fact]
  public void Dark_ShownTabStandsOutFromOtherTabs()
  {
    // Given
    TabBarPalette palette = TabBarPalette.Dark;

    // When
    double tab = Brightness(palette.Tab);
    double shownTab = Brightness(palette.ShownTab);

    // Then
    Assert.True(shownTab > tab);
  }

  [Fact]
  public void Dark_TextIsLightOnTheDarkTabs()
  {
    // Given
    TabBarPalette palette = TabBarPalette.Dark;

    // When
    double text = Brightness(palette.Text);
    double shownTab = Brightness(palette.ShownTab);

    // Then
    Assert.True(text - shownTab > 0.5);
  }

  private static double Brightness(Color color)
  {
    return ((color.R * 0.299) + (color.G * 0.587) + (color.B * 0.114)) / 255;
  }
}
