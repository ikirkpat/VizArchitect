using Avalonia.Media;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The colors a region is drawn in, worked out from the one picked for it: a hint of it behind the
/// region, and a darker one for its border and name that always stands out against that.
/// </summary>
public static class RegionTones
{
  private const double FillShare = 0.12;
  private const double LeastContrast = 4.5;
  private const double DarkerStep = 0.9;
  private const byte White = 255;

  /// <summary>What's behind a region: white with a hint of its color.</summary>
  public static Color FillOf(RegionColor color)
  {
    Color picked = Color.Parse(color.Value);

    return Color.FromRgb(Lightened(picked.R), Lightened(picked.G), Lightened(picked.B));
  }

  /// <summary>
  /// A region's border and name: its color, darkened until it has a contrast of at least 4.5 to 1
  /// against <see cref="FillOf"/>.
  /// </summary>
  public static Color BorderOf(RegionColor color)
  {
    double fill = LuminanceOf(FillOf(color));
    Color border = Color.Parse(color.Value);
    while (ContrastOf(fill, LuminanceOf(border)) < LeastContrast)
    {
      border = Color.FromRgb(Darkened(border.R), Darkened(border.G), Darkened(border.B));
    }

    return border;
  }

  private static byte Lightened(byte channel) => (byte)(White - ((White - channel) * FillShare));

  private static byte Darkened(byte channel) => (byte)(channel * DarkerStep);

  // How far apart two brightnesses are, from 1 for the same to 21 for black on white, as WCAG
  // (the web's accessibility rules) measures it.
  private static double ContrastOf(double lighter, double darker) => (lighter + 0.05) / (darker + 0.05);

  private static double LuminanceOf(Color color)
  {
    return (0.2126 * LinearOf(color.R)) + (0.7152 * LinearOf(color.G)) + (0.0722 * LinearOf(color.B));
  }

  private static double LinearOf(byte channel)
  {
    double share = channel / (double)White;

    return share <= 0.04045 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
  }
}
