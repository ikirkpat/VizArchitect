using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class FindDialogViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeScopeRef OrdersLevel = CodeScopeRef.ForComponent(OrdersId);

  [Fact]
  public void SearchText_AsksCoreFromTheLevel_WithoutTheWholeSystemAtFirst()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    FindDialogViewModel dialog = new FindDialogViewModel(openSystem, OrdersLevel, CodeGrouping.Namespace);
    bool searchesSystemAtFirst = dialog.SearchesEntireSystem;

    // When
    dialog.SearchText = "store";

    // Then
    Assert.False(searchesSystemAtFirst);
    FindRequest request = openSystem.FindRequests[^1];
    Assert.Equal("store", request.Search);
    Assert.Equal(OrdersLevel, request.Scope);
    Assert.False(request.SearchesEntireSystem);
  }

  [Fact]
  public void Results_ShowEachItemsNameKindAndContext_InCoresOrder()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    FoundItemDto api = BuildUnit("Orders API");
    FoundItemDto store = Store();
    openSystem.ScriptFind(api, store);
    FindDialogViewModel dialog = new FindDialogViewModel(openSystem, OrdersLevel, CodeGrouping.Namespace);

    // When
    dialog.SearchText = "o";

    // Then
    Assert.Equal(new[] { "Orders API", "Store" }, dialog.Results.Select(result => result.Name));
    FoundItemViewModel shown = dialog.Results[1];
    Assert.Equal("«class»", shown.KindLabel);
    Assert.Equal("Orders › Orders API › Shop", shown.ContextText);
    Assert.Same(store, shown.Item);
  }

  [Fact]
  public void Results_SelectTheFirstOne_SoEnterPicksIt()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.ScriptFind(BuildUnit("Orders API"), Store());
    FindDialogViewModel dialog = new FindDialogViewModel(openSystem, OrdersLevel, CodeGrouping.Namespace);

    // When
    dialog.SearchText = "o";

    // Then
    Assert.Same(dialog.Results[0], dialog.SelectedResult);
  }

  [Fact]
  public void SearchesEntireSystem_Checked_SearchesAgainWithIt()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    FindDialogViewModel dialog = new FindDialogViewModel(openSystem, OrdersLevel, CodeGrouping.Namespace);
    dialog.SearchText = "store";

    // When
    dialog.SearchesEntireSystem = true;

    // Then
    Assert.True(openSystem.FindRequests[^1].SearchesEntireSystem);
    Assert.Equal("store", openSystem.FindRequests[^1].Search);
  }

  [Fact]
  public void Pick_KeepsThePickedItem()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.ScriptFind(BuildUnit("Orders API"), Store());
    FindDialogViewModel dialog = new FindDialogViewModel(openSystem, OrdersLevel, CodeGrouping.Namespace);
    dialog.SearchText = "o";

    // When
    dialog.Pick(dialog.Results[1]);

    // Then
    Assert.Equal("Store", dialog.Picked?.Name);
  }

  [Fact]
  public void Search_UsesWindowGroupingAndActiveLevelScope()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    FindDialogViewModel dialog = new FindDialogViewModel(openSystem, OrdersLevel, CodeGrouping.Folder);

    // When
    dialog.SearchText = "store";

    // Then
    FindRequest request = openSystem.FindRequests[^1];
    Assert.Equal(CodeGrouping.Folder, request.Grouping);
    Assert.Equal(OrdersLevel, request.Scope);
  }

  [Fact]
  public void Pick_WithWay_KeepsWay()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.ScriptFind(BuildUnit("Orders API"), Store());
    FindDialogViewModel dialog = new FindDialogViewModel(openSystem, OrdersLevel, CodeGrouping.Namespace);
    dialog.SearchText = "o";

    // When
    dialog.Pick(dialog.Results[0], OpenWay.NewWindow);

    // Then
    Assert.Equal("Orders API", dialog.Picked?.Name);
    Assert.Equal(OpenWay.NewWindow, dialog.PickedWay);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void Search_WithTheViewOff_LeavesRegionsOut(bool isShowingRegions)
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    FindDialogViewModel dialog = new FindDialogViewModel(openSystem, OrdersLevel, CodeGrouping.Namespace, isShowingRegions);

    // When
    dialog.SearchText = "domain";

    // Then
    Assert.Equal(isShowingRegions, openSystem.FindRequests[^1].ShowsRegions);
  }

  private static FoundItemDto BuildUnit(string name)
  {
    return new FoundItemDto(name, "«build unit»", new[] { "Orders" }, FoundPlace.CurrentLevel, OrdersLevel, ItemId.Parse("api"), null);
  }

  private static FoundItemDto Store()
  {
    CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
    CodeScopeRef level = CodeScopeRef.ForBox(CodeBoxRef.ForNode(owner, CodeKey.Parse("N:Shop")));
    CodeBoxRef box = CodeBoxRef.ForNode(owner, CodeKey.Parse("T:Shop.Store"));
    return new FoundItemDto("Store", "«class»", new[] { "Orders", "Orders API", "Shop" }, FoundPlace.InsideCurrentLevel, level, null, box);
  }
}
