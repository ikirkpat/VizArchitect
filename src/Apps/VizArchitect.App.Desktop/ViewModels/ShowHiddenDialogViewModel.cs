using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// View → Show Hidden: lists the boxes hidden on a map level, narrowed by a search, and shows the
/// ones the user picks right away. It has nothing to confirm; closing it changes nothing more.
/// </summary>
public partial class ShowHiddenDialogViewModel : ObservableObject
{
  private readonly MapLevelViewModel level;

  [ObservableProperty]
  private string searchText = string.Empty;

  /// <summary>
  /// Creates the dialog for the boxes hidden on a level.
  /// </summary>
  public ShowHiddenDialogViewModel(MapLevelViewModel level)
  {
    this.level = level;
    RefreshMatches();
  }

  /// <summary>
  /// The hidden boxes whose text has the search text anywhere in it, ignoring case; every hidden
  /// box while the search is blank.
  /// </summary>
  public ObservableCollection<HiddenBoxViewModel> Matches { get; } = new ObservableCollection<HiddenBoxViewModel>();

  /// <summary>
  /// Shows the picked boxes on the level right away, and drops them from the list.
  /// </summary>
  public void Show(IReadOnlyList<HiddenBoxViewModel> picked)
  {
    if (picked.Count == 0)
    {
      return;
    }

    level.Show(picked);
    RefreshMatches();
  }

  partial void OnSearchTextChanged(string value) => RefreshMatches();

  private void RefreshMatches()
  {
    string search = SearchText.Trim();
    IEnumerable<HiddenBoxViewModel> matches = level.HiddenBoxes
      .Where(box => box.Text.Contains(search, StringComparison.OrdinalIgnoreCase));

    Matches.Clear();
    foreach (HiddenBoxViewModel match in matches)
    {
      Matches.Add(match);
    }
  }
}
