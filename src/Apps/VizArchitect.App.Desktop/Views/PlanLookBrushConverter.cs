using System.Globalization;
using Avalonia.Data.Converters;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Turns an item's <see cref="PlanLook"/> into the color the map fills it with in the scope looked
/// at, for a swatch beside it in a list. No change gives no brush. View models name only the look,
/// so they need no Avalonia types.
/// </summary>
public sealed class PlanLookBrushConverter : IValueConverter
{
  /// <summary>The converter the XAML uses.</summary>
  public static PlanLookBrushConverter Instance { get; } = new PlanLookBrushConverter();

  /// <inheritdoc />
  public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
  {
    if (value is not PlanLook look)
    {
      return null;
    }

    return PlanBrushes.FillOf(look, true);
  }

  /// <inheritdoc />
  /// <remarks>Swatches only show a color, so this never runs.</remarks>
  public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
  {
    throw new NotSupportedException();
  }
}
