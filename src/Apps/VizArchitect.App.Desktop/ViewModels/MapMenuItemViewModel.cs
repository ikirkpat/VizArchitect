using System.Windows.Input;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One entry in a map level's right-click menu.
/// </summary>
public sealed class MapMenuItemViewModel
{
  /// <summary>
  /// Creates a menu entry.
  /// </summary>
  /// <param name="header">The text shown for the entry.</param>
  /// <param name="command">What the entry does when picked.</param>
  /// <param name="shortcutKey">The key that, with the platform's command key, also runs it; null if none.</param>
  public MapMenuItemViewModel(string header, ICommand command, string? shortcutKey = null)
  {
    Header = header;
    Command = command;
    ShortcutKey = shortcutKey;
  }

  /// <summary>
  /// The text shown for the entry.
  /// </summary>
  public string Header { get; }

  /// <summary>
  /// What the entry does when picked.
  /// </summary>
  public ICommand Command { get; }

  /// <summary>
  /// The key that, with the platform's command key (Ctrl, or Cmd on macOS), also runs the entry,
  /// such as "G"; the menu shows it beside the entry. Null if the entry has no shortcut.
  /// </summary>
  public string? ShortcutKey { get; }
}
