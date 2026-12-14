using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapNavigatorTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");

  [Fact]
  public void Open_InPlace_VisitsInActiveTab()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    MapTabViewModel tab = map.Tabs.Active;

    // When
    map.Navigator.Open(MapPlace.ForComponent(OrdersId), OpenWay.InPlace);

    // Then
    Assert.Same(tab, Assert.Single(map.Tabs.Tabs));
    Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.True(tab.History.CanGoBack);
  }

  [Fact]
  public void Open_NewTab_NotOpen_AddsTab()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    MapTabViewModel origin = map.Tabs.Active;
    MapLevelViewModel systemLevel = map.Level;

    // When
    map.Navigator.Open(MapPlace.ForComponent(OrdersId), OpenWay.NewTabInFront);

    // Then
    Assert.Equal(2, map.Tabs.Tabs.Count);
    Assert.NotSame(origin, map.Tabs.Active);
    Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.Same(systemLevel, origin.Current?.Level);
  }

  [Fact]
  public void Open_NewTabBehind_KeepsShowingTheOrigin()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    MapTabViewModel origin = map.Tabs.Active;
    MapLevelViewModel systemLevel = map.Level;

    // When
    map.Navigator.Open(MapPlace.ForComponent(OrdersId), OpenWay.NewTabBehind);

    // Then
    Assert.Equal(2, map.Tabs.Tabs.Count);
    Assert.Same(origin, map.Tabs.Active);
    Assert.Same(systemLevel, map.Level);
  }

  [Fact]
  public void Open_NewTab_PlaceOpenInThisWindow_SwitchesToIt()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    map.Navigator.Open(MapPlace.ForComponent(OrdersId), OpenWay.NewTabBehind);
    MapTabViewModel ordersTab = map.Tabs.Tabs[1];

    // When
    map.Navigator.Open(MapPlace.ForComponent(OrdersId), OpenWay.NewTabInFront);

    // Then
    Assert.Equal(2, map.Tabs.Tabs.Count);
    Assert.Same(ordersTab, map.Tabs.Active);
    Assert.Same(ordersTab.Current?.Level, map.Level);
  }

  [Fact]
  public void Open_NewTab_SamePlaceAsOrigin_KeepsOriginView()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    MapViewSpot spot = new MapViewSpot(2, 30, 40);
    map.Level.NoteView(spot);

    // When
    map.Navigator.OpenCurrent(OpenWay.NewTabInFront);

    // Then
    Assert.Equal(2, map.Tabs.Tabs.Count);
    Assert.Same(map.Tabs.Tabs[1], map.Tabs.Active);
    Assert.Equal(spot, map.Tabs.Active.Current?.View);
  }

  [Fact]
  public void OpenSelectedOrCurrent_OneBoxSelected_OpensIt()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    map.Level.Select(OrdersId.Value);

    // When
    map.Navigator.OpenSelectedOrCurrent(OpenWay.NewTabInFront);

    // Then
    ComponentLevelViewModel shown = Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.Equal(OrdersId, shown.ComponentId);
    Assert.Equal(2, map.Tabs.Tabs.Count);
  }

  [Fact]
  public void OpenSelectedOrCurrent_SeveralSelected_OpensCurrentPlace()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    MapLevelViewModel systemLevel = map.Level;
    systemLevel.Selection.Replace(new[] { OrdersId.Value, BillingId.Value }, Array.Empty<MapLineViewModel>());

    // When
    map.Navigator.OpenSelectedOrCurrent(OpenWay.NewTabInFront);

    // Then
    Assert.Equal(2, map.Tabs.Tabs.Count);
    Assert.Same(systemLevel, map.Level);
  }

  [Fact]
  public void OpenCurrent_NeverSwitchesToExistingTab()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    map.Navigator.OpenCurrent(OpenWay.NewTabInFront);

    // When
    map.Navigator.OpenCurrent(OpenWay.NewTabInFront);

    // Then
    Assert.Equal(3, map.Tabs.Tabs.Count);
    Assert.Same(map.Tabs.Tabs[2], map.Tabs.Active);
  }

  [Fact]
  public void Open_NewTabBehind_RunsArrivalWhenTheTabShows()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    List<MapLevelViewModel> arrivedAt = new List<MapLevelViewModel>();
    map.Navigator.Open(MapPlace.ForComponent(OrdersId), OpenWay.NewTabBehind, arrivedAt.Add);
    bool arrivedBeforeShown = arrivedAt.Count > 0;

    // When
    map.ShowTab(map.Tabs.Tabs[1]);

    // Then
    Assert.False(arrivedBeforeShown);
    Assert.Same(map.Level, Assert.Single(arrivedAt));
  }

  [Fact]
  public void Open_NewWindow_PlaceOpenInThisWindow_StillOpensWindow()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    map.Navigator.Open(MapPlace.ForComponent(OrdersId), OpenWay.NewTabBehind);
    List<MapPlace> openedInWindows = new List<MapPlace>();
    map.Navigator.OpenNewWindow = (place, arrival) => openedInWindows.Add(place);

    // When
    map.Navigator.Open(MapPlace.ForComponent(OrdersId), OpenWay.NewWindow);

    // Then
    Assert.Equal(MapPlace.ForComponent(OrdersId), Assert.Single(openedInWindows));
    Assert.Equal(2, map.Tabs.Tabs.Count);
    Assert.IsType<SystemLevelViewModel>(map.Level);
  }

  [Fact]
  public void OpenSelectedOrCurrent_NewWindow_SeveralSelected_OpensCurrentPlace()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling();
    map.Level.Selection.Replace(new[] { OrdersId.Value, BillingId.Value }, Array.Empty<MapLineViewModel>());
    List<MapPlace> openedInWindows = new List<MapPlace>();
    map.Navigator.OpenNewWindow = (place, arrival) => openedInWindows.Add(place);

    // When
    map.Navigator.OpenSelectedOrCurrent(OpenWay.NewWindow);

    // Then
    Assert.Equal(MapPlace.SystemLevel, Assert.Single(openedInWindows));
    Assert.Single(map.Tabs.Tabs);
  }

  private static SystemMapViewModel MapWithOrdersAndBilling()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddComponent(BillingId, "Billing", null);
    return new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
  }
}
