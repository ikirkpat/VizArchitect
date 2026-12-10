using CommunityToolkit.Mvvm.Input;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A View → Line Labels entry that acts on every pattern at once, such as Hide All. It never shows
/// a check.
/// </summary>
public sealed class LineLabelsActionViewModel : ILineLabelsEntry
{
  /// <summary>
  /// Creates the entry.
  /// </summary>
  /// <param name="name">The entry's text.</param>
  /// <param name="command">What clicking it does.</param>
  public LineLabelsActionViewModel(string name, IRelayCommand command)
  {
    Name = name;
    ToggleCommand = command;
  }

  /// <inheritdoc />
  public string Name { get; }

  /// <inheritdoc />
  public bool IsShown => false;

  /// <inheritdoc />
  public IRelayCommand ToggleCommand { get; }
}
