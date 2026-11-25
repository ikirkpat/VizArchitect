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
  public MapMenuItemViewModel(string header, ICommand command)
  {
    Header = header;
    Command = command;
  }

  /// <summary>
  /// The text shown for the entry.
  /// </summary>
  public string Header { get; }

  /// <summary>
  /// What the entry does when picked.
  /// </summary>
  public ICommand Command { get; }
}
