using Avalonia;
using Avalonia.Input;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The platform's keys for shortcuts.
/// </summary>
public static class PlatformKeys
{
  /// <summary>
  /// The command key: Ctrl on Windows and Linux, Cmd on macOS.
  /// </summary>
  public static KeyModifiers CommandModifiers()
  {
    KeyModifiers? platformModifiers = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers;
    if (platformModifiers is null)
    {
      return KeyModifiers.Control;
    }

    return platformModifiers.Value;
  }
}
