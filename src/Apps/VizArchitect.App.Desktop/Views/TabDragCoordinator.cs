using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Carries a tab dragged off its bar between windows, as a web browser does. Past
/// <see cref="Map.TabDetachRule"/>, the tab comes off as a window of its own that follows the
/// pointer (a window's only tab, other than the primary's, takes its window along instead). Over
/// another window's tab bar, that bar opens a gap where the tab would go; let go there, the tab
/// joins that window, and let go anywhere else, the window stays where it is. The primary window
/// makes one and registers every window's tab bar with it.
/// </summary>
public sealed class TabDragCoordinator
{
  private readonly AppSessionViewModel session;
  private readonly List<MainWindow> windows = new List<MainWindow>();
  private MainWindow? dragged;
  private MapTabViewModel? draggedTab;
  private PixelPoint grabOffset;
  private MapTabBar? gapBar;

  /// <summary>
  /// Creates the coordinator for the app's windows.
  /// </summary>
  public TabDragCoordinator(AppSessionViewModel session)
  {
    this.session = session;
  }

  /// <summary>
  /// Lets a window's tabs be dragged off its bar, and onto it from other windows.
  /// </summary>
  public void Register(MainWindow window)
  {
    windows.Add(window);
    window.TabStrip.DragCoordinator = this;
  }

  /// <summary>
  /// Forgets a window that closed.
  /// </summary>
  public void Unregister(MainWindowViewModel closed) => windows.RemoveAll(window => window.DataContext == closed);

  /// <summary>
  /// Takes a tab dragged past the detach distance off its bar: into a new window, or, for a
  /// window's only tab, that window itself. Returns false, changing nothing, for the primary
  /// window's last tab, which stays on its bar.
  /// </summary>
  /// <param name="from">The bar the tab is dragged off.</param>
  /// <param name="tab">The tab dragged.</param>
  /// <param name="pointer">The pointer, in screen pixels.</param>
  /// <param name="grab">Where in its window the pointer holds the tab, in screen pixels.</param>
  public bool Detach(MapTabBar from, MapTabViewModel tab, PixelPoint pointer, PixelPoint grab)
  {
    MainWindow? source = windows.FirstOrDefault(window => window.TabStrip == from);
    if (source?.DataContext is not MainWindowViewModel sourceViewModel)
    {
      return false;
    }

    // A split window holds its own copy of the tab, which is the one carried from then on.
    SystemMapViewModel map = sourceViewModel.Map!;
    bool isOnlyTab = !sourceViewModel.IsPrimary && map.Tabs.Tabs.Count == 1;
    if (isOnlyTab)
    {
      dragged = source;
      draggedTab = tab;
    }
    else
    {
      MainWindowViewModel? opened = session.SplitToNewWindow(tab, sourceViewModel);
      if (opened is not null)
      {
        dragged = windows.FirstOrDefault(window => window.DataContext == opened);
        draggedTab = opened.Map!.Tabs.Active;
      }
    }

    if (dragged is null)
    {
      return false;
    }

    grabOffset = grab;
    DragTo(pointer);
    return true;
  }

  /// <summary>
  /// The dragged window follows the pointer; a tab bar under it opens a gap where the tab would go.
  /// </summary>
  public void DragTo(PixelPoint pointer)
  {
    if (dragged is null)
    {
      return;
    }

    dragged.Position = pointer - grabOffset;
    MapTabBar? under = BarAt(pointer);
    if (gapBar is not null && gapBar != under)
    {
      gapBar.HideDropGap();
    }

    gapBar = under;
    gapBar?.ShowDropGap(pointer);
  }

  /// <summary>
  /// Lets go of the dragged tab: over a tab bar it joins that window at the gap; anywhere else its
  /// window stays where it is.
  /// </summary>
  public void Drop(PixelPoint pointer)
  {
    if (dragged is null || draggedTab is null)
    {
      return;
    }

    MapTabBar? target = BarAt(pointer);

    gapBar?.HideDropGap();

    if (target is not null)
    {
      int index = target.DropIndexAt(pointer);
      MainWindow targetWindow = windows.First(window => window.TabStrip == target);
      MainWindowViewModel fromWindow = (MainWindowViewModel)dragged.DataContext!;
      MainWindowViewModel toWindow = (MainWindowViewModel)targetWindow.DataContext!;

      session.JoinTab(draggedTab, fromWindow, toWindow, index);
      targetWindow.Activate();
    }

    dragged = null;
    draggedTab = null;
    gapBar = null;
  }

  // The tab bar of another window under the pointer, or null; the dragged window's own bar, which
  // follows the pointer, never counts.
  private MapTabBar? BarAt(PixelPoint pointer)
  {
    return windows
      .Where(window => window != dragged && window.IsVisible)
      .Select(window => window.TabStrip)
      .FirstOrDefault(bar => bar.ScreenBounds().Contains(pointer));
  }
}
