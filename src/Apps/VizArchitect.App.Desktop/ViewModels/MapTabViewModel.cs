using CommunityToolkit.Mvvm.ComponentModel;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One tab of a window's map: the place it shows and its own Back and Forward history.
/// </summary>
public partial class MapTabViewModel : ObservableObject
{
  /// <summary>The tab's label: the name of the place it shows, its last breadcrumb.</summary>
  [ObservableProperty]
  private string name = string.Empty;

  /// <summary>
  /// Creates a tab with the history it starts from.
  /// </summary>
  /// <param name="history">Where the tab has been. Its current place is the one the tab shows.</param>
  public MapTabViewModel(NavigationHistory history)
  {
    History = history;
    Name = history.Current?.Name ?? string.Empty;
  }

  /// <summary>
  /// Where the tab has been, for its Back and Forward. Its current place is the one the tab shows.
  /// </summary>
  public NavigationHistory History { get; }

  /// <summary>
  /// What to do on the tab's place the first time it shows, such as select and center a box, for
  /// a tab opened behind. Null once done, or when there's nothing to do.
  /// </summary>
  public Action<MapLevelViewModel>? PendingArrival { get; set; }

  /// <summary>
  /// The place the tab shows, as it was last left. Null only before the tab first shows a level.
  /// </summary>
  public HistoryPlace? Current => History.Current;

  /// <summary>
  /// A copy of the tab's history, for a tab opened from this one: Back in the new tab comes back
  /// here, while this tab's own history stays as it is.
  /// </summary>
  public NavigationHistory CopyHistory() => History.Copy();

  /// <summary>
  /// Names the place the tab shows, in its history and on the tab.
  /// </summary>
  public void NameCurrent(string placeName)
  {
    History.NameCurrent(placeName);
    Name = placeName;
  }
}
