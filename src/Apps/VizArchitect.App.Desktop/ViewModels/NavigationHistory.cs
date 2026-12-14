namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The places the architect has gone to on one open system's map, in order, and which one is
/// shown now, for Back and Forward as in a web browser. Screen state: it lasts while the system is
/// open and is never saved.
/// </summary>
public sealed class NavigationHistory
{
  private readonly List<HistoryPlace> places = new List<HistoryPlace>();
  private int currentIndex = -1;

  /// <summary>
  /// The place shown now; null before the first visit.
  /// </summary>
  public HistoryPlace? Current => currentIndex < 0 ? null : places[currentIndex];

  /// <summary>
  /// Whether there's a place before the current one.
  /// </summary>
  public bool CanGoBack => currentIndex > 0;

  /// <summary>
  /// Whether the architect has gone back, so there's a place after the current one.
  /// </summary>
  public bool CanGoForward => currentIndex < places.Count - 1;

  /// <summary>
  /// The places before the current one, newest first, for the list beside Back. A new list on
  /// each read.
  /// </summary>
  public IReadOnlyList<HistoryPlace> BackPlaces
  {
    get
    {
      List<HistoryPlace> backPlaces = places.Take(Math.Max(currentIndex, 0)).ToList();
      backPlaces.Reverse();
      return backPlaces;
    }
  }

  /// <summary>
  /// A new history with the same places, the same one current, for a tab opened from this one.
  /// </summary>
  public NavigationHistory Copy() => CopyFor(level => level);

  /// <summary>
  /// A new history with the same places, the same one current, each shown by the level
  /// <paramref name="levelIn"/> gives for it, for a tab moved to a window with its own levels.
  /// </summary>
  /// <param name="levelIn">The level of the other window that shows the same place.</param>
  public NavigationHistory CopyFor(Func<MapLevelViewModel, MapLevelViewModel> levelIn)
  {
    NavigationHistory copy = new NavigationHistory();
    foreach (HistoryPlace place in places)
    {
      MapLevelViewModel level = levelIn(place.Level);
      copy.places.Add(place with { Level = level });
    }

    copy.currentIndex = currentIndex;
    return copy;
  }

  /// <summary>
  /// Notes that the architect went to a level. The places after the current one are forgotten, as
  /// in a web browser. Going to the level already current adds nothing.
  /// </summary>
  public void Visit(MapLevelViewModel level)
  {
    if (Current?.Level == level)
    {
      return;
    }

    int forwardCount = places.Count - currentIndex - 1;
    places.RemoveRange(currentIndex + 1, forwardCount);
    places.Add(new HistoryPlace(level, string.Empty, null, null));
    currentIndex = places.Count - 1;
  }

  /// <summary>
  /// Keeps what was selected and how far the current place was zoomed and panned, as the architect
  /// leaves it. Does nothing before the first visit.
  /// </summary>
  public void Leave(string? selectedKey, MapViewSpot? view)
  {
    if (Current is not HistoryPlace current)
    {
      return;
    }

    places[currentIndex] = current with { SelectedKey = selectedKey, View = view };
  }

  /// <summary>
  /// Names the current place, as its last breadcrumb reads now. Does nothing before the first
  /// visit.
  /// </summary>
  public void NameCurrent(string name)
  {
    if (Current is not HistoryPlace current)
    {
      return;
    }

    places[currentIndex] = current with { Name = name };
  }

  /// <summary>
  /// Moves to the place before the current one and returns it; null when there's none.
  /// </summary>
  public HistoryPlace? Back()
  {
    if (!CanGoBack)
    {
      return null;
    }

    currentIndex--;
    return Current;
  }

  /// <summary>
  /// Moves to the place after the current one and returns it; null when there's none.
  /// </summary>
  public HistoryPlace? Forward()
  {
    if (!CanGoForward)
    {
      return null;
    }

    currentIndex++;
    return Current;
  }

  /// <summary>
  /// Moves back to one of the places before the current one and returns it; the places after it
  /// become forward places. Null when the place isn't one of the back places.
  /// </summary>
  public HistoryPlace? BackTo(HistoryPlace place)
  {
    if (!BackPlaces.Any(backPlace => ReferenceEquals(backPlace, place)))
    {
      return null;
    }

    ReturnTo(place);
    return Current;
  }

  /// <summary>
  /// Makes a place in the history current again without dropping any, for the map coming back to
  /// the place the architect left. Does nothing for a place not in the history.
  /// </summary>
  public void ReturnTo(HistoryPlace place)
  {
    int index = places.FindIndex(candidate => ReferenceEquals(candidate, place));
    if (index < 0)
    {
      return;
    }

    currentIndex = index;
  }

  /// <summary>
  /// Forgets a place whose level no longer exists, with every other visit to that level, so Back
  /// and Forward move past them. The same place stays current, unless it's dropped: then the one
  /// before it is current.
  /// </summary>
  public void Drop(HistoryPlace place)
  {
    MapLevelViewModel goneLevel = place.Level;
    bool isCurrentDropped = Current?.Level == goneLevel;
    int keptBeforeCurrent = places.Take(currentIndex).Count(candidate => candidate.Level != goneLevel);
    places.RemoveAll(candidate => candidate.Level == goneLevel);
    currentIndex = isCurrentDropped ? keptBeforeCurrent - 1 : keptBeforeCurrent;
    if (currentIndex < 0 && places.Count > 0)
    {
      currentIndex = 0;
    }
  }
}
