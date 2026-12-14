using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapTabsViewModelTests
{
  [Fact]
  public void OpenTab_InFront_GoesRightAfterActiveAndActivates()
  {
    // Given
    MapLevelViewModel firstLevel = NavigationHistoryTests.NewLevel();
    MapTabViewModel first = TabAt(firstLevel);
    MapLevelViewModel lastLevel = NavigationHistoryTests.NewLevel();
    MapTabViewModel last = TabAt(lastLevel);
    MapTabsViewModel tabs = new MapTabsViewModel(first);
    tabs.Tabs.Add(last);
    MapLevelViewModel level = NavigationHistoryTests.NewLevel();
    NavigationHistory history = first.CopyHistory();

    // When
    MapTabViewModel opened = tabs.OpenTab(level, history, true);

    // Then
    Assert.Equal(new[] { first, opened, last }, tabs.Tabs);
    Assert.Same(opened, tabs.Active);
  }

  [Fact]
  public void OpenTab_Behind_GoesRightAfterActiveAndKeepsActive()
  {
    // Given
    MapLevelViewModel firstLevel = NavigationHistoryTests.NewLevel();
    MapTabViewModel first = TabAt(firstLevel);
    MapTabsViewModel tabs = new MapTabsViewModel(first);
    MapLevelViewModel level = NavigationHistoryTests.NewLevel();
    NavigationHistory history = first.CopyHistory();

    // When
    MapTabViewModel opened = tabs.OpenTab(level, history, false);

    // Then
    Assert.Equal(new[] { first, opened }, tabs.Tabs);
    Assert.Same(first, tabs.Active);
  }

  [Fact]
  public void OpenTab_CopiesHistory()
  {
    // Given
    MapLevelViewModel origin = NavigationHistoryTests.NewLevel();
    MapLevelViewModel opened = NavigationHistoryTests.NewLevel();
    MapTabViewModel first = TabAt(origin);
    MapTabsViewModel tabs = new MapTabsViewModel(first);

    // When
    NavigationHistory history = first.CopyHistory();
    MapTabViewModel tab = tabs.OpenTab(opened, history, true);

    // Then
    Assert.Same(opened, tab.Current?.Level);
    Assert.Equal(new[] { origin }, tab.History.BackPlaces.Select(place => place.Level));
    Assert.Same(origin, first.Current?.Level);
    Assert.False(first.History.CanGoForward);
  }

  [Fact]
  public void FindOpen_ReturnsTabOnSamePlace()
  {
    // Given
    MapLevelViewModel shown = NavigationHistoryTests.NewLevel();
    MapLevelViewModel firstLevel = NavigationHistoryTests.NewLevel();
    MapTabViewModel first = TabAt(firstLevel);
    MapTabsViewModel tabs = new MapTabsViewModel(first);
    NavigationHistory history = first.CopyHistory();
    MapTabViewModel opened = tabs.OpenTab(shown, history, false);

    // When
    MapTabViewModel? found = tabs.FindOpen(shown);

    // Then
    Assert.Same(opened, found);
  }

  [Fact]
  public void FindOpen_PlaceOnlyInHistory_IsNull()
  {
    // Given
    MapLevelViewModel left = NavigationHistoryTests.NewLevel();
    MapTabViewModel first = TabAt(left);
    MapLevelViewModel right = NavigationHistoryTests.NewLevel();
    first.History.Visit(right);
    MapTabsViewModel tabs = new MapTabsViewModel(first);

    // When
    MapTabViewModel? found = tabs.FindOpen(left);

    // Then
    Assert.Null(found);
  }

  [Fact]
  public void Activate_ShowsTheTab()
  {
    // Given
    MapLevelViewModel firstLevel = NavigationHistoryTests.NewLevel();
    MapTabViewModel first = TabAt(firstLevel);
    MapTabsViewModel tabs = new MapTabsViewModel(first);
    MapLevelViewModel level = NavigationHistoryTests.NewLevel();
    NavigationHistory history = first.CopyHistory();
    MapTabViewModel opened = tabs.OpenTab(level, history, false);

    // When
    tabs.Activate(opened);

    // Then
    Assert.Same(opened, tabs.Active);
  }

  [Fact]
  public void Close_Active_ActivatesRightNeighbour()
  {
    // Given
    MapTabsViewModel tabs = ThreeTabs(out MapTabViewModel first, out MapTabViewModel middle, out MapTabViewModel last);
    tabs.Activate(middle);

    // When
    tabs.Close(middle);

    // Then
    Assert.Equal(new[] { first, last }, tabs.Tabs);
    Assert.Same(last, tabs.Active);
  }

  [Fact]
  public void Close_LastInRow_ActivatesLeftNeighbour()
  {
    // Given
    MapTabsViewModel tabs = ThreeTabs(out MapTabViewModel first, out MapTabViewModel middle, out MapTabViewModel last);
    tabs.Activate(last);

    // When
    tabs.Close(last);

    // Then
    Assert.Equal(new[] { first, middle }, tabs.Tabs);
    Assert.Same(middle, tabs.Active);
  }

  [Fact]
  public void Close_NotActive_KeepsActive()
  {
    // Given
    MapTabsViewModel tabs = ThreeTabs(out MapTabViewModel first, out MapTabViewModel middle, out MapTabViewModel last);
    tabs.Activate(first);

    // When
    tabs.Close(last);

    // Then
    Assert.Equal(new[] { first, middle }, tabs.Tabs);
    Assert.Same(first, tabs.Active);
  }

  [Fact]
  public void CloseOthers_KeepsOnlyThatTab()
  {
    // Given
    MapTabsViewModel tabs = ThreeTabs(out MapTabViewModel first, out MapTabViewModel middle, out _);
    tabs.Activate(first);

    // When
    tabs.CloseOthers(middle);

    // Then
    Assert.Same(middle, Assert.Single(tabs.Tabs));
    Assert.Same(middle, tabs.Active);
  }

  [Fact]
  public void Close_LastTab_RaisesEmptied()
  {
    // Given
    MapLevelViewModel onlyLevel = NavigationHistoryTests.NewLevel();
    MapTabViewModel only = TabAt(onlyLevel);
    MapTabsViewModel tabs = new MapTabsViewModel(only);
    int emptiedCount = 0;
    tabs.Emptied += (sender, args) => emptiedCount++;

    // When
    tabs.Close(only);

    // Then
    Assert.Equal(1, emptiedCount);
  }

  [Fact]
  public void Move_ReordersTab()
  {
    // Given
    MapTabsViewModel tabs = ThreeTabs(out MapTabViewModel first, out MapTabViewModel middle, out MapTabViewModel last);

    // When
    tabs.Move(first, 3);

    // Then
    Assert.Equal(new[] { middle, last, first }, tabs.Tabs);
  }

  [Fact]
  public void Move_ToItsOwnSpot_ChangesNothing()
  {
    // Given
    MapTabsViewModel tabs = ThreeTabs(out MapTabViewModel first, out MapTabViewModel middle, out MapTabViewModel last);

    // When
    tabs.Move(middle, 2);

    // Then
    Assert.Equal(new[] { first, middle, last }, tabs.Tabs);
  }

  [Fact]
  public void TakeOut_LastTabOfPrimary_IsRefused()
  {
    // Given
    MapLevelViewModel onlyLevel = NavigationHistoryTests.NewLevel();
    MapTabViewModel only = TabAt(onlyLevel);
    MapTabsViewModel tabs = new MapTabsViewModel(only);
    tabs.KeepsLastTab = true;

    // When
    tabs.TakeOut(only);

    // Then
    Assert.False(tabs.CanTakeOut(only));
    Assert.Same(only, Assert.Single(tabs.Tabs));
  }

  [Fact]
  public void CanTakeOut_LastTabOfSecondary_IsTrue()
  {
    // Given
    MapLevelViewModel onlyLevel = NavigationHistoryTests.NewLevel();
    MapTabViewModel only = TabAt(onlyLevel);
    MapTabsViewModel tabs = new MapTabsViewModel(only);

    // When
    bool canTakeOut = tabs.CanTakeOut(only);

    // Then
    Assert.True(canTakeOut);
  }

  [Fact]
  public void TakeOut_Active_ShowsItsNeighbour()
  {
    // Given
    MapTabsViewModel tabs = ThreeTabs(out MapTabViewModel first, out MapTabViewModel middle, out MapTabViewModel last);
    tabs.Activate(middle);

    // When
    tabs.TakeOut(middle);

    // Then
    Assert.Equal(new[] { first, last }, tabs.Tabs);
    Assert.Same(last, tabs.Active);
  }

  [Fact]
  public void Insert_AtIndex_KeepsTabsHistory()
  {
    // Given
    MapTabsViewModel tabs = ThreeTabs(out MapTabViewModel first, out MapTabViewModel middle, out MapTabViewModel last);
    MapLevelViewModel incomingLevel = NavigationHistoryTests.NewLevel();
    MapTabViewModel incoming = TabAt(incomingLevel);
    HistoryPlace? incomingPlace = incoming.Current;

    // When
    tabs.Insert(incoming, 1);

    // Then
    Assert.Equal(new[] { first, incoming, middle, last }, tabs.Tabs);
    Assert.Same(incoming, tabs.Active);
    Assert.Same(incomingPlace, incoming.Current);
  }

  private static MapTabsViewModel ThreeTabs(out MapTabViewModel first, out MapTabViewModel middle, out MapTabViewModel last)
  {
    MapLevelViewModel firstLevel = NavigationHistoryTests.NewLevel();
    first = TabAt(firstLevel);
    MapTabsViewModel tabs = new MapTabsViewModel(first);

    MapLevelViewModel middleLevel = NavigationHistoryTests.NewLevel();
    NavigationHistory middleHistory = first.CopyHistory();
    middle = tabs.OpenTab(middleLevel, middleHistory, false);

    MapLevelViewModel lastLevel = NavigationHistoryTests.NewLevel();
    NavigationHistory lastHistory = first.CopyHistory();
    last = tabs.OpenTab(lastLevel, lastHistory, false);

    int lastIndex = tabs.Tabs.IndexOf(last);
    tabs.Tabs.Move(lastIndex, 2);

    return tabs;
  }

  private static MapTabViewModel TabAt(MapLevelViewModel level)
  {
    NavigationHistory history = new NavigationHistory();
    history.Visit(level);
    return new MapTabViewModel(history);
  }
}
