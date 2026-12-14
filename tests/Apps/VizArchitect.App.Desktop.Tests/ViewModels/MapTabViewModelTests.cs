using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapTabViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeBoxRef Order = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));
  private static readonly CodeScopeRef OrderScope = CodeScopeRef.ForBox(Order);
  private static readonly CodeBoxRef Save = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Order.Save"));

  [Fact]
  public void Name_OfTheShownTabOnTheWorld_IsWorld()
  {
    // Given
    SystemMapViewModel map = MapOfShop();

    // When
    map.Show(MapPlace.World);

    // Then
    Assert.Equal(MapText.World, map.Tabs.Active.Name);
  }

  [Fact]
  public void Name_OfTabOpenedBehindOnAComponent_IsItsName()
  {
    // Given
    SystemMapViewModel map = MapOfShop();

    // When
    MapPlace ordersPlace = MapPlace.ForComponent(OrdersId);
    map.Navigator.Open(ordersPlace, OpenWay.NewTabBehind);

    // Then
    Assert.Equal("Orders", map.Tabs.Tabs[1].Name);
  }

  [Fact]
  public void Name_OfTabOpenedBehindOnAType_IsTheTypeName()
  {
    // Given
    SystemMapViewModel map = MapOfShop();

    // When
    MapPlace orderPlace = MapPlace.ForCode(OrderScope);
    map.Navigator.Open(orderPlace, OpenWay.NewTabBehind);

    // Then
    Assert.Equal("Order", map.Tabs.Tabs[1].Name);
  }

  [Fact]
  public void Name_OfTabOpenedBehindOnAFlow_IsTheMemberName()
  {
    // Given
    SystemMapViewModel map = MapOfShop();

    // When
    MapPlace savePlace = MapPlace.ForFlow(Save);
    map.Navigator.Open(savePlace, OpenWay.NewTabBehind);

    // Then
    Assert.Equal("Save()", map.Tabs.Tabs[1].Name);
  }

  private static SystemMapViewModel MapOfShop()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, null);

    CodeBoxRef apiBox = CodeBoxRef.ForOwner(Api);
    CodeScopeRef apiScope = CodeScopeRef.ForBox(apiBox);
    CodeCrumbDto[] typePath =
    {
      new CodeCrumbDto("Orders API", apiScope),
      new CodeCrumbDto("Order", OrderScope),
    };
    CodeCrumbDto[] memberPath = typePath.Append(new CodeCrumbDto("Save()", CodeScopeRef.ForBox(Save))).ToArray();
    openSystem.ScriptCodeMap(OrderScope, new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), typePath));

    FlowNodeDto root = new FlowNodeDto("0", "member:save", FlowNodeKind.Method, "Save()", null, Save, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, null);
    openSystem.ScriptMethodFlow(Save, new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), memberPath));

    return new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
  }
}
