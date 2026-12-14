using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The colours a tab bar is drawn in, one set per theme. Tabs and the + button are a shade
/// lighter than the bar, and the tab shown is lighter again, so it stands out.
/// </summary>
public sealed class TabBarPalette
{
  /// <summary>The colours for the dark theme.</summary>
  public static readonly TabBarPalette Dark = new TabBarPalette(
    Color.FromRgb(0x20, 0x20, 0x20),
    Color.FromRgb(0x2D, 0x2D, 0x2D),
    Color.FromRgb(0x3C, 0x3C, 0x3C),
    Color.FromRgb(0xE8, 0xEA, 0xED),
    Color.FromRgb(0x44, 0x44, 0x44));

  /// <summary>The colours for the light theme.</summary>
  public static readonly TabBarPalette Light = new TabBarPalette(
    Color.FromRgb(0xDE, 0xE1, 0xE6),
    Color.FromRgb(0xEC, 0xEE, 0xF1),
    Color.FromRgb(0xFF, 0xFF, 0xFF),
    Color.FromRgb(0x20, 0x21, 0x24),
    Color.FromRgb(0xC4, 0xC7, 0xCC));

  /// <summary>
  /// Creates a palette from its colours.
  /// </summary>
  /// <param name="bar">The bar behind the tabs.</param>
  /// <param name="tab">A tab not shown, and the + button.</param>
  /// <param name="shownTab">The tab shown.</param>
  /// <param name="text">Tab names and the × and + glyphs.</param>
  /// <param name="divider">The line between tabs.</param>
  public TabBarPalette(Color bar, Color tab, Color shownTab, Color text, Color divider)
  {
    Bar = bar;
    Tab = tab;
    ShownTab = shownTab;
    Text = text;
    Divider = divider;
    BarBrush = new ImmutableSolidColorBrush(bar);
    TabBrush = new ImmutableSolidColorBrush(tab);
    ShownTabBrush = new ImmutableSolidColorBrush(shownTab);
    TextBrush = new ImmutableSolidColorBrush(text);
    DividerPen = new ImmutablePen(new ImmutableSolidColorBrush(divider), 1);
  }

  /// <summary>The bar behind the tabs.</summary>
  public Color Bar { get; }

  /// <summary>A tab not shown, and the + button: a shade lighter than the bar.</summary>
  public Color Tab { get; }

  /// <summary>The tab shown.</summary>
  public Color ShownTab { get; }

  /// <summary>Tab names and the × and + glyphs.</summary>
  public Color Text { get; }

  /// <summary>The line between tabs.</summary>
  public Color Divider { get; }

  /// <summary>Paints the bar.</summary>
  public IBrush BarBrush { get; }

  /// <summary>Paints a tab not shown, and the + button.</summary>
  public IBrush TabBrush { get; }

  /// <summary>Paints the tab shown.</summary>
  public IBrush ShownTabBrush { get; }

  /// <summary>Paints tab names and glyphs.</summary>
  public IBrush TextBrush { get; }

  /// <summary>Draws the line between tabs.</summary>
  public IPen DividerPen { get; }

  /// <summary>
  /// The palette for a theme: dark for the dark theme, light for any other.
  /// </summary>
  public static TabBarPalette For(ThemeVariant theme)
  {
    if (theme == ThemeVariant.Dark)
    {
      return Dark;
    }

    return Light;
  }
}
