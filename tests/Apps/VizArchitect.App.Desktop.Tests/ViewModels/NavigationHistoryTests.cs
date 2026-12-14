using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class NavigationHistoryTests
{
  [Fact]
  public void Visit_TwoLevels_CanGoBackToTheFirst()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);

    // When
    history.Visit(second);
    HistoryPlace? back = history.Back();

    // Then
    Assert.Same(first, back?.Level);
    Assert.Same(first, history.Current?.Level);
  }

  [Fact]
  public void Back_ThenForward_ReturnsToTheSecond()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);
    history.Back();

    // When
    HistoryPlace? forward = history.Forward();

    // Then
    Assert.Same(second, forward?.Level);
    Assert.False(history.CanGoForward);
  }

  [Fact]
  public void Visit_AfterBack_ClearsTheForwardPlaces()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    MapLevelViewModel third = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);
    history.Back();

    // When
    history.Visit(third);

    // Then
    Assert.False(history.CanGoForward);
    Assert.Same(first, history.Back()?.Level);
  }

  [Fact]
  public void Visit_TheLevelAlreadyCurrent_AddsNothing()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);

    // When
    history.Visit(second);

    // Then
    Assert.Same(first, history.Back()?.Level);
    Assert.False(history.CanGoBack);
  }

  [Fact]
  public void Leave_KeepsTheSelectionAndViewOnTheCurrentPlace()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    MapViewSpot view = new MapViewSpot(2, 30, -40);
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);

    // When
    history.Leave("orders", view);
    history.Visit(second);
    HistoryPlace? back = history.Back();

    // Then
    Assert.Equal("orders", back?.SelectedKey);
    Assert.Equal(view, back?.View);
  }

  [Fact]
  public void NameCurrent_RenamesOnlyTheCurrentPlace()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.NameCurrent("Shop");
    history.Visit(second);

    // When
    history.NameCurrent("Orders");

    // Then
    Assert.Equal("Orders", history.Current?.Name);
    Assert.Equal("Shop", history.Back()?.Name);
  }

  [Fact]
  public void CanGoBack_WithOnePlace_IsFalse()
  {
    // Given
    NavigationHistory history = new NavigationHistory();

    // When
    history.Visit(NewLevel());

    // Then
    Assert.False(history.CanGoBack);
    Assert.Null(history.Back());
  }

  [Fact]
  public void BackPlaces_AreNewestFirst()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    MapLevelViewModel third = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);

    // When
    history.Visit(third);

    // Then
    Assert.Equal(new[] { second, first }, history.BackPlaces.Select(place => place.Level));
  }

  [Fact]
  public void BackTo_APlace_MakesThePlacesAfterItForward()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    MapLevelViewModel third = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);
    history.Visit(third);
    HistoryPlace firstPlace = history.BackPlaces[1];

    // When
    HistoryPlace? shown = history.BackTo(firstPlace);

    // Then
    Assert.Same(first, shown?.Level);
    Assert.False(history.CanGoBack);
    Assert.Same(second, history.Forward()?.Level);
    Assert.Same(third, history.Forward()?.Level);
  }

  [Fact]
  public void Drop_APlace_NextBackMovesPastIt()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    MapLevelViewModel third = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);
    history.Visit(third);

    // When
    history.Drop(history.BackPlaces[0]);

    // Then
    Assert.Same(third, history.Current?.Level);
    Assert.Same(first, history.Back()?.Level);
  }

  [Fact]
  public void Drop_TheCurrentPlace_KeepsTheOneBeforeCurrent()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    MapLevelViewModel third = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);
    history.Visit(third);

    // When
    history.Drop(history.Current!);

    // Then
    Assert.Same(second, history.Current?.Level);
    Assert.False(history.CanGoForward);
  }

  [Fact]
  public void Drop_APlace_DropsEveryVisitToItsLevel()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    MapLevelViewModel third = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);
    history.Visit(first);
    history.Visit(third);

    // When
    history.Drop(history.BackPlaces[0]);

    // Then
    Assert.Equal(new[] { second }, history.BackPlaces.Select(place => place.Level));
  }

  [Fact]
  public void ReturnTo_AForwardPlace_MakesItCurrent()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);
    HistoryPlace secondPlace = history.Current!;
    history.Back();

    // When
    history.ReturnTo(secondPlace);

    // Then
    Assert.Same(second, history.Current?.Level);
    Assert.False(history.CanGoForward);
  }

  [Fact]
  public void Copy_KeepsThePlacesAndWhichIsCurrent()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);
    history.Back();

    // When
    NavigationHistory copy = history.Copy();

    // Then
    Assert.Same(first, copy.Current?.Level);
    Assert.True(copy.CanGoForward);
  }

  [Fact]
  public void Copy_ThenVisit_LeavesTheOriginalAlone()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    NavigationHistory copy = history.Copy();

    // When
    copy.Visit(second);

    // Then
    Assert.Same(first, history.Current?.Level);
    Assert.False(history.CanGoBack);
  }

  [Fact]
  public void CopyFor_ShowsEachPlaceWithTheOtherWindowsLevel()
  {
    // Given
    MapLevelViewModel first = NewLevel();
    MapLevelViewModel second = NewLevel();
    MapLevelViewModel otherFirst = NewLevel();
    MapLevelViewModel otherSecond = NewLevel();
    NavigationHistory history = new NavigationHistory();
    history.Visit(first);
    history.Visit(second);

    // When
    NavigationHistory copy = history.CopyFor(level => level == first ? otherFirst : otherSecond);

    // Then
    Assert.Same(otherSecond, copy.Current?.Level);
    Assert.Equal(new[] { otherFirst }, copy.BackPlaces.Select(place => place.Level));
  }

  /// <summary>Makes a system level over a system with an API build unit that has code.</summary>
  internal static MapLevelViewModel NewLevel()
  {
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    return new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
  }
}
