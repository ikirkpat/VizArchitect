using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapMenuTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");

  [Theory]
  [InlineData(MapPlaceKind.World, "shop")]
  [InlineData(MapPlaceKind.System, "orders")]
  [InlineData(MapPlaceKind.Component, "api")]
  [InlineData(MapPlaceKind.Code, "node:build-unit:orders/api#T:Shop.Order")]
  public void BoxMenu_HasOpenInNewTab_WhereOpenIs(MapPlaceKind kind, string boxKey)
  {
    // Given
    SystemMapViewModel map = MapOfShop();
    map.Show(PlaceOf(kind));
    map.Level.Select(boxKey);

    // When
    List<string> headers = map.Level.BoxMenuItems.Select(item => item.Header).ToList();

    // Then
    int openIndex = headers.IndexOf(MapText.Open);
    Assert.Equal(MapText.OpenInNewTab, headers[openIndex + 1]);
    Assert.Equal(MapText.SplitToNewWindow, headers[openIndex + 2]);
  }

  [Fact]
  public void OpenInNewTab_OnAComponent_OpensItInAFrontTab()
  {
    // Given
    SystemMapViewModel map = MapOfShop();
    map.Level.Select(OrdersId.Value);
    MapMenuItemViewModel openInNewTab = map.Level.BoxMenuItems.Single(item => item.Header == MapText.OpenInNewTab);

    // When
    openInNewTab.Command.Execute(null);

    // Then
    Assert.Equal(2, map.Tabs.Tabs.Count);
    Assert.Equal(OrdersId, Assert.IsType<ComponentLevelViewModel>(map.Level).ComponentId);
  }

  [Fact]
  public void SplitToNewWindow_OnAComponent_OpensItInANewWindow()
  {
    // Given
    SystemMapViewModel map = MapOfShop();
    List<MapPlace> openedInWindows = new List<MapPlace>();
    map.Navigator.OpenNewWindow = (place, arrival) => openedInWindows.Add(place);
    map.Level.Select(OrdersId.Value);
    MapMenuItemViewModel split = map.Level.BoxMenuItems.Single(item => item.Header == MapText.SplitToNewWindow);

    // When
    split.Command.Execute(null);

    // Then
    Assert.Equal(MapPlace.ForComponent(OrdersId), Assert.Single(openedInWindows));
    Assert.Single(map.Tabs.Tabs);
  }

  private static MapPlace PlaceOf(MapPlaceKind kind)
  {
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
    switch (kind)
    {
      case MapPlaceKind.World:
        return MapPlace.World;
      case MapPlaceKind.Component:
        return MapPlace.ForComponent(OrdersId);
      case MapPlaceKind.Code:
        return MapPlace.ForCode(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api)));
      default:
        return MapPlace.SystemLevel;
    }
  }

  private static SystemMapViewModel MapOfShop()
  {
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
    CodeBoxRef order = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Order"));
    CodeBoxDto orderBox = new CodeBoxDto(order, "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeMapDto apiMap = new CodeMapDto(new[] { orderBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    openSystem.ScriptCodeMap(apiScope, apiMap);
    return new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
  }
}
