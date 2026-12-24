using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Turns a <see cref="RegionColor"/> into a brush of that color, for a swatch. View models name only
/// the color, so they need no Avalonia types.
/// </summary>
public sealed class RegionColorBrushConverter : IValueConverter
{
  /// <summary>The converter the XAML uses.</summary>
  public static RegionColorBrushConverter Instance { get; } = new RegionColorBrushConverter();

  /// <inheritdoc />
  public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
  {
    if (value is not RegionColor color)
    {
      return null;
    }

    return new SolidColorBrush(Color.Parse(color.Value));
  }

  /// <inheritdoc />
  /// <remarks>Swatches only show a color, so this never runs.</remarks>
  public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
  {
    throw new NotSupportedException();
  }
}
