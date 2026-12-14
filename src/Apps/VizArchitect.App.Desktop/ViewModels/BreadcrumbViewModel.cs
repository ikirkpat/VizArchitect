using System.Windows.Input;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One step in the path above the map, such as the system or a component. Clicking it shows that
/// level; its menu opens it in a new tab.
/// </summary>
public sealed class BreadcrumbViewModel
{
  /// <summary>
  /// Creates a breadcrumb.
  /// </summary>
  public BreadcrumbViewModel(string text, ICommand command, bool isCurrent, ICommand openInCommand)
  {
    Text = text;
    Command = command;
    IsCurrent = isCurrent;
    OpenInCommand = openInCommand;
  }

  /// <summary>
  /// The name of the system or item.
  /// </summary>
  public string Text { get; }

  /// <summary>
  /// Shows this level.
  /// </summary>
  public ICommand Command { get; }

  /// <summary>
  /// Opens this level the way its parameter, an <see cref="OpenWay"/>, says: the breadcrumb
  /// menu's Open in New Tab, and a middle-click or a click with the command key.
  /// </summary>
  public ICommand OpenInCommand { get; }

  /// <summary>
  /// Whether this is the level shown now. The current breadcrumb isn't clickable.
  /// </summary>
  public bool IsCurrent { get; }
}
