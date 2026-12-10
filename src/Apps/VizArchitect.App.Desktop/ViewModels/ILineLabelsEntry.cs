using CommunityToolkit.Mvvm.Input;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One entry in View → Line Labels: Hide All, Show All, or a pattern's own check box.
/// </summary>
public interface ILineLabelsEntry
{
  /// <summary>The entry's text.</summary>
  string Name { get; }

  /// <summary>Whether it shows a check: a pattern whose labels are shown; never for Hide All or Show All.</summary>
  bool IsShown { get; }

  /// <summary>What clicking it does.</summary>
  IRelayCommand ToggleCommand { get; }
}
