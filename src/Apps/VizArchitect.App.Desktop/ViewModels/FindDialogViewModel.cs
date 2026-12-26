using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// View → Find: searches the system by part of a name from the level shown, and keeps the item the
/// user picks so the map can jump to it once the dialog closes. Items on the level come first, then
/// items inside it, then, with Search Entire System checked, the rest of the system.
/// </summary>
public partial class FindDialogViewModel : ObservableObject
{
  private readonly IOpenSystem openSystem;
  private readonly CodeGrouping grouping;
  private readonly CodeScopeRef? scope;
  private readonly bool isShowingRegions;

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
  /// <param name="grouping">How the window groups build units' code, for where each item found is placed.</param>
  /// <param name="isShowingRegions">Whether the window shows regions, so they're found too.</param>
  public FindDialogViewModel(IOpenSystem openSystem, CodeScopeRef? scope, CodeGrouping grouping, bool isShowingRegions = false)
  {
    this.openSystem = openSystem;
    this.scope = scope;
    this.grouping = grouping;
    this.isShowingRegions = isShowingRegions;
  }

  /// <summary>The items found, in the order Core gives them.</summary>
  public ObservableCollection<FoundItemViewModel> Results { get; } = new ObservableCollection<FoundItemViewModel>();

  /// <summary>The item the user picked, or null if they haven't.</summary>
  public FoundItemDto? Picked { get; private set; }

  /// <summary>Where the picked item's level opens: in place unless picked with a new-tab click.</summary>
  public OpenWay PickedWay { get; private set; } = OpenWay.InPlace;

  /// <summary>
  /// Keeps an item as the one to jump to, and where its level opens. The dialog closes after.
  /// </summary>
  public void Pick(FoundItemViewModel result, OpenWay way = OpenWay.InPlace)
  {
    Picked = result.Item;
    PickedWay = way;
  }

  partial void OnSearchTextChanged(string value) => RefreshResults();

  partial void OnSearchesEntireSystemChanged(bool value) => RefreshResults();

  // Searches again and selects the first item, so Enter picks it straight away.
  private void RefreshResults()
  {
    FindRequest request = new FindRequest(SearchText, scope, SearchesEntireSystem, grouping, ShowsRegions: isShowingRegions);
    IReadOnlyList<FoundItemDto> found = openSystem.Find(request);

    Results.Clear();
    foreach (FoundItemDto item in found)
    {
      Results.Add(new FoundItemViewModel(item));
    }

    SelectedResult = Results.FirstOrDefault();
  }
}
