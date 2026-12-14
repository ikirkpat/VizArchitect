namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Opens places in a map's tabs the way they were asked for: in the tab shown, in a new tab in
/// front or behind, or in a new window. A place already shown by a tab switches to that tab
/// instead of opening it twice.
/// </summary>
public sealed class MapNavigator
{
  private readonly SystemMapViewModel map;

  /// <summary>
  /// Creates the navigator for a map.
  /// </summary>
  public MapNavigator(SystemMapViewModel map)
  {
    this.map = map;
  }

  /// <summary>
  /// Opens a place in a new window, then runs the arrival there. Set by the window; null opens
  /// nothing.
  /// </summary>
  public Action<MapPlace, Action<MapLevelViewModel>?>? OpenNewWindow { get; set; }

  /// <summary>
  /// Opens a place the way given. A new tab on a place a tab already shows switches to that tab.
  /// </summary>
  /// <param name="place">The place to open.</param>
  /// <param name="way">Where it opens.</param>
  /// <param name="arrival">What to do on the place once it shows, such as select a box.</param>
  public void Open(MapPlace place, OpenWay way, Action<MapLevelViewModel>? arrival = null)
  {
    if (way == OpenWay.InPlace)
    {
      map.Show(place);
      arrival?.Invoke(map.Level);
      return;
    }

    if (way == OpenWay.NewWindow)
    {
      OpenNewWindow?.Invoke(place, arrival);
      return;
    }

    MapLevelViewModel level = map.LevelFor(place);
    if (map.Tabs.FindOpen(level) is MapTabViewModel open)
    {
      map.ShowTab(open);
      arrival?.Invoke(map.Level);
      return;
    }

    OpenInNewTabOrWindow(place, way, arrival);
  }

  /// <summary>
  /// Opens a place in a new tab, in front or behind, or in a new window, never switching to a tab
  /// already showing it. In place opens nothing.
  /// </summary>
  /// <param name="place">The place to open.</param>
  /// <param name="way">Where it opens.</param>
  /// <param name="arrival">What to do on the place once it shows, such as select a box.</param>
  public void OpenInNewTabOrWindow(MapPlace place, OpenWay way, Action<MapLevelViewModel>? arrival)
  {
    if (way == OpenWay.NewWindow)
    {
      OpenNewWindow?.Invoke(place, arrival);
      return;
    }

    if (way == OpenWay.InPlace)
    {
      return;
    }

    bool isInFront = way == OpenWay.NewTabInFront;
    map.OpenTab(place, isInFront, arrival);
  }

  /// <summary>
  /// Opens the one selected box's place the way given, as Ctrl+T does; with no box or several
  /// selected, or a box that doesn't open, opens the place shown.
  /// </summary>
  public void OpenSelectedOrCurrent(OpenWay way)
  {
    MapLevelViewModel level = map.Level;
    if (level.Selection.SingleBox is MapBoxViewModel box)
    {
      BoxOpenRequest request = new BoxOpenRequest(box, way);
      if (level.OpenBoxCommand.CanExecute(request))
      {
        level.OpenBoxCommand.Execute(request);
        return;
      }
    }

    OpenCurrent(way);
  }

  /// <summary>
  /// Opens the place shown again in a new tab or window, as the tab bar's + does. It never
  /// switches to a tab, since the tab shown already shows it.
  /// </summary>
  public void OpenCurrent(OpenWay way)
  {
    MapPlace place = map.PlaceOf(map.Level);
    OpenInNewTabOrWindow(place, way, null);
  }
}
