using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One View → Line Labels entry: whether the labels of one pattern's lines are shown.
/// </summary>
public partial class LabelToggleViewModel : ObservableObject, ILineLabelsEntry
{
  private readonly Action changed;

  [ObservableProperty]
  private bool isShown = true;

  /// <summary>
  /// Creates the entry for a pattern, shown at first.
  /// </summary>
  /// <param name="name">The pattern's name, which is also its lines' label.</param>
  /// <param name="changed">Told when the entry is switched.</param>
  public LabelToggleViewModel(string name, Action changed)
  {
    Name = name;
    this.changed = changed;
  }

  /// <summary>
  /// The pattern's name, which is also its lines' label.
  /// </summary>
  public string Name { get; }

  [RelayCommand]
  private void Toggle()
  {
    IsShown = !IsShown;
    changed();
  }
}
