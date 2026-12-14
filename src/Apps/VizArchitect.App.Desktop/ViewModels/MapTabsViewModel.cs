using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A window's map tabs, in their order along the tab bar, and the one shown.
/// </summary>
public partial class MapTabsViewModel : ObservableObject
{
  /// <summary>The tab shown. Always one of <see cref="Tabs"/>.</summary>
  [ObservableProperty]
  private MapTabViewModel active;

  /// <summary>
  /// Creates a window's tabs with one tab, shown.
  /// </summary>
  public MapTabsViewModel(MapTabViewModel first)
  {
    Tabs = new ObservableCollection<MapTabViewModel> { first };
    active = first;
  }

  /// <summary>
  /// The tabs, in their order along the tab bar.
  /// </summary>
  public ObservableCollection<MapTabViewModel> Tabs { get; }

  /// <summary>
  /// Raised when the last tab is closed, so its window closes. The tab stays until then.
  /// </summary>
  public event EventHandler? Emptied;

  /// <summary>
  /// Opens a tab on a level right after the one shown, as a web browser does.
  /// </summary>
  /// <param name="level">The level the new tab shows.</param>
  /// <param name="history">The history the new tab starts from, usually a copy of the shown tab's.</param>
  /// <param name="isInFront">Whether the new tab is shown at once, or waits behind until clicked.</param>
  public MapTabViewModel OpenTab(MapLevelViewModel level, NavigationHistory history, bool isInFront)
  {
    history.Visit(level);
    MapTabViewModel tab = new MapTabViewModel(history);
    int index = Tabs.IndexOf(Active) + 1;
    Tabs.Insert(index, tab);
    if (isInFront)
    {
      Activate(tab);
    }

    return tab;
  }

  /// <summary>
  /// The tab that shows a level now, or null when no tab does. A level a tab only has in its
  /// history doesn't count.
  /// </summary>
  public MapTabViewModel? FindOpen(MapLevelViewModel level)
  {
    return Tabs.FirstOrDefault(tab => tab.Current?.Level == level);
  }

  /// <summary>
  /// Shows a tab.
  /// </summary>
  public void Activate(MapTabViewModel tab)
  {
    Active = tab;
  }

  /// <summary>
  /// Closes a tab. Closing the one shown shows its right neighbour, or its left one at the end of
  /// the row, as a web browser does. Closing the last tab raises <see cref="Emptied"/> instead.
  /// </summary>
  public void Close(MapTabViewModel tab)
  {
    int index = Tabs.IndexOf(tab);
    if (index < 0)
    {
      return;
    }

    if (Tabs.Count == 1)
    {
      Emptied?.Invoke(this, EventArgs.Empty);
      return;
    }

    if (tab == Active)
    {
      ActivateNeighbourOf(index);
    }

    Tabs.RemoveAt(index);
  }

  /// <summary>
  /// Whether the last tab must stay: true for the primary window, which always keeps one.
  /// </summary>
  public bool KeepsLastTab { get; set; }

  /// <summary>
  /// Whether a tab can be dragged off to another window: any tab but the primary window's last.
  /// </summary>
  public bool CanTakeOut(MapTabViewModel tab) => Tabs.Contains(tab) && (Tabs.Count > 1 || !KeepsLastTab);

  /// <summary>
  /// Moves a tab along the bar to a drop spot: 0 is before the first tab, the number of tabs after
  /// the last.
  /// </summary>
  public void Move(MapTabViewModel tab, int dropIndex)
  {
    int from = Tabs.IndexOf(tab);
    if (from < 0)
    {
      return;
    }

    int wanted = dropIndex;
    if (dropIndex > from)
    {
      wanted = dropIndex - 1;
    }

    int lastIndex = Tabs.Count - 1;
    int to = Math.Clamp(wanted, 0, lastIndex);
    if (to != from)
    {
      Tabs.Move(from, to);
    }
  }

  /// <summary>
  /// Takes a tab out, with its history, to go to another window. Taking out the tab shown shows
  /// its neighbour. Refused, changing nothing, for the primary window's last tab.
  /// </summary>
  public bool TakeOut(MapTabViewModel tab)
  {
    if (!CanTakeOut(tab))
    {
      return false;
    }

    int index = Tabs.IndexOf(tab);
    if (tab == Active && Tabs.Count > 1)
    {
      ActivateNeighbourOf(index);
    }

    Tabs.RemoveAt(index);
    return true;
  }

  /// <summary>
  /// Puts a tab from another window at a drop spot, with its history, and shows it.
  /// </summary>
  public void Insert(MapTabViewModel tab, int dropIndex)
  {
    int index = Math.Clamp(dropIndex, 0, Tabs.Count);
    Tabs.Insert(index, tab);
    Activate(tab);
  }

  /// <summary>
  /// Closes every tab but one, and shows it.
  /// </summary>
  public void CloseOthers(MapTabViewModel kept)
  {
    if (!Tabs.Contains(kept))
    {
      return;
    }

    Activate(kept);
    foreach (MapTabViewModel tab in Tabs.Where(tab => tab != kept).ToList())
    {
      Tabs.Remove(tab);
    }
  }

  // Shows the right neighbour of the tab at an index, or its left one at the end of the row.
  private void ActivateNeighbourOf(int index)
  {
    int neighbour = index - 1;
    if (index + 1 < Tabs.Count)
    {
      neighbour = index + 1;
    }

    Activate(Tabs[neighbour]);
  }
}
