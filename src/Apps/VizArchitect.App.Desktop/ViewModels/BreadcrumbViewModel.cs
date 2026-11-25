using System.Windows.Input;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One step in the path above the map, such as the system or a component. Clicking it shows that
/// level.
/// </summary>
public sealed class BreadcrumbViewModel
{
  /// <summary>
  /// Creates a breadcrumb.
  /// </summary>
  public BreadcrumbViewModel(string text, ICommand command, bool isCurrent)
  {
    Text = text;
    Command = command;
    IsCurrent = isCurrent;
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
  /// Whether this is the level shown now. The current breadcrumb isn't clickable.
  /// </summary>
  public bool IsCurrent { get; }
}
