using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Input;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Turns a menu entry's shortcut key, such as "G", into the gesture the menu shows beside it: that
/// key with the platform's command key (Ctrl+G, or Cmd+G on macOS). No key gives no gesture. View
/// models name only the key, so they need no Avalonia types.
/// </summary>
public sealed class ShortcutKeyConverter : IValueConverter
{
  /// <summary>The converter the XAML uses.</summary>
  public static ShortcutKeyConverter Instance { get; } = new ShortcutKeyConverter();

  /// <inheritdoc />
  public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
  {
    if (value is not string keyText || !Enum.TryParse(keyText, out Key key))
    {
      return null;
    }

    KeyModifiers commandModifiers = PlatformKeys.CommandModifiers();
    return new KeyGesture(key, commandModifiers);
  }

  /// <inheritdoc />
  /// <remarks>Menus only show shortcuts, so this never runs.</remarks>
  public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
  {
    throw new NotSupportedException();
  }
}
