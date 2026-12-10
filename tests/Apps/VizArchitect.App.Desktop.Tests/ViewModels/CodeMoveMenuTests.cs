using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodeMoveMenuTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeBoxRef Order = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));

  [Fact]
  public void ItemsFor_UnderAPlan_HasCutEnabled()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, () => null, (node, name) => { });

    // When
    IReadOnlyList<MapMenuItemViewModel> items = menu.ItemsFor(OrderBox(openSystem));

    // Then
    MapMenuItemViewModel cut = Assert.Single(items, item => item.Header == MapText.Cut);
    Assert.True(cut.Command.CanExecute(null));
  }

  [Fact]
  public void ItemsFor_WithNoPlanOpen_HasCutGrayedOut()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, () => null, (node, name) => { });

    // When
    IReadOnlyList<MapMenuItemViewModel> items = menu.ItemsFor(OrderBox(openSystem));

    // Then
    MapMenuItemViewModel cut = Assert.Single(items, item => item.Header == MapText.Cut);
    Assert.False(cut.Command.CanExecute(null));
  }

  [Fact]
  public void Cut_SetsTheMapsCutItem()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrder();
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    List<(CodeBoxRef Node, string Name)> cuts = new List<(CodeBoxRef Node, string Name)>();
    CodeMoveMenu menu = new CodeMoveMenu(openSystem, () => null, (node, name) => cuts.Add((node, name)));

    // When
    menu.Cut(OrderBox(openSystem));

    // Then
    Assert.Equal(new[] { (Order, "Order") }, cuts);
  }

  private static FakeOpenSystem OpenSystemWithOrder()
  {
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    CodeBoxDto order = CodeLevelViewModelTests.Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, CodeLevelViewModelTests.MapOf(order));
    return openSystem;
  }

  private static MapBoxViewModel OrderBox(FakeOpenSystem openSystem)
  {
    CodeLevelViewModel level = CodeLevelViewModelTests.NewLevel(openSystem, ApiScope);
    return level.Boxes.Single(box => box.Name == "Order");
  }
}
