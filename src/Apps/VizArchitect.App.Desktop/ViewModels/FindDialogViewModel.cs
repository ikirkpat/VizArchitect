using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// View → Find: searches the system by part of a name from the level shown, and keeps the item the
/// user picks so the map can jump to it once the dialog closes. Items on the level come first, then
/// items inside it, then, with Search Entire System checked, the rest of the system.
/// </summary>
public partial class FindDialogViewModel : ObservableObject
{
  private readonly IOpenSystem openSystem;
  private readonly CodeScopeRef? scope;

  [ObservableProperty]
  private string searchText = string.Empty;

  [ObservableProperty]
  private bool searchesEntireSystem;

  [ObservableProperty]
  private FoundItemViewModel? selectedResult;

  /// <summary>
  /// Creates the dialog for searching from a level.
  /// </summary>
  /// <param name="openSystem">The system searched.</param>
  /// <param name="scope">The level shown: a component's or a code level, or null for the system's.</param>
  public FindDialogViewModel(IOpenSystem openSystem, CodeScopeRef? scope)
  {
    this.openSystem = openSystem;
    this.scope = scope;
  }

  /// <summary>The items found, in the order Core gives them.</summary>
  public ObservableCollection<FoundItemViewModel> Results { get; } = new ObservableCollection<FoundItemViewModel>();

  /// <summary>The item the user picked, or null if they haven't.</summary>
  public FoundItemDto? Picked { get; private set; }

  /// <summary>
  /// Keeps an item as the one to jump to. The dialog closes after.
  /// </summary>
  public void Pick(FoundItemViewModel result)
  {
    Picked = result.Item;
  }

  partial void OnSearchTextChanged(string value) => RefreshResults();

  partial void OnSearchesEntireSystemChanged(bool value) => RefreshResults();

  // Searches again and selects the first item, so Enter picks it straight away.
  private void RefreshResults()
  {
    FindRequest request = new FindRequest(SearchText, scope, SearchesEntireSystem);
    IReadOnlyList<FoundItemDto> found = openSystem.Find(request);

    Results.Clear();
    foreach (FoundItemDto item in found)
    {
      Results.Add(new FoundItemViewModel(item));
    }

    SelectedResult = Results.FirstOrDefault();
  }
}
