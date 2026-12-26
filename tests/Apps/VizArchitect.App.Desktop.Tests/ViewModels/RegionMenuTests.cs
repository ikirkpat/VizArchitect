using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RegionMenuTests
{
  private static readonly string[] DetailItems = { MapText.EditRegion, MapText.RenameRegion, MapText.RegionColor, MapText.RemoveRegion };

  [Fact]
  public void MapItems_HaveAddRegion_AndNotWhileReadOnly()
  {
    // Given
    bool canEdit = true;
    RegionMenu menu = NewMenu(CodeScopeRef.ForSystem(), () => canEdit);

    // When
    MapMenuItemViewModel whileEditing = Assert.Single(menu.MapItems());
    bool isOnWhileEditing = whileEditing.Command.CanExecute(null);
    canEdit = false;
    MapMenuItemViewModel whileReadOnly = Assert.Single(menu.MapItems());

    // Then
    Assert.Equal(MapText.AddRegion, whileEditing.Header);
    Assert.True(isOnWhileEditing);
    Assert.False(whileReadOnly.Command.CanExecute(null));
  }

  [Fact]
  public void RegionItems_HaveAddAndMove_AndAreNoneOnALevelThatHoldsNoRegions()
  {
    // Given
    RegionMenu menu = NewMenu(CodeScopeRef.ForSystem(), () => true);
    RegionMenu menuWithoutRegions = NewMenu(null, () => true);

    // When
    IReadOnlyList<MapMenuItemViewModel> items = menu.RegionItems();
    IReadOnlyList<MapMenuItemViewModel> noItems = menuWithoutRegions.RegionItems();

    // Then
    Assert.Equal(new[] { MapText.AddRegion, MapText.AddSubRegion, MapText.MoveToRegion }.Concat(DetailItems), items.Select(item => item.Header));
    Assert.Empty(noItems);
  }

  [Fact]
  public void MapItems_OnALevelThatHoldsNoRegions_AreNone()
  {
    // Given
    RegionMenu menu = NewMenu(null, () => true);

    // When
    IReadOnlyList<MapMenuItemViewModel> items = menu.MapItems();

    // Then
    Assert.Empty(items);
  }

  [Fact]
  public async Task MapItems_AfterTheMapWasBusy_TellTheMenuAddRegionIsOnAgain()
  {
    // Given
    MapActivity activity = new MapActivity(new InlineBackgroundRunner());
    SystemLevelViewModel level = new SystemLevelViewModel(FakeOpenSystem.NewSystem(), new ScriptedDialogService(), _ => { }, activity);
    MapMenuItemViewModel shownItem = level.MapMenuItems.Single(item => item.Header == MapText.AddRegion);
    List<bool> answers = new List<bool>();
    shownItem.Command.CanExecuteChanged += (sender, args) => answers.Add(shownItem.Command.CanExecute(null));

    // When
    await activity.WriteInBackground(() => { });

    // Then
    Assert.Contains(false, answers);
    Assert.True(answers[^1]);
  }

  private static RegionMenu NewMenu(
    CodeScopeRef? level,
    Func<bool> canEdit,
    FakeOpenSystem? openSystem = null,
    Func<IReadOnlyList<CodeBoxRef>?>? selected = null,
    int subRegionsShown = 0)
  {
    MapActivity activity = new MapActivity(new InlineBackgroundRunner());

    return new RegionMenu(
      openSystem ?? FakeOpenSystem.NewSystem(),
      new ScriptedDialogService(),
      activity,
      () => level,
      () => null,
      selected ?? (() => null),
      () => subRegionsShown,
      canEdit);
  }

  [Fact]
  public void NodeItems_HaveMoveToRegion_AndRemoveOnlyWhenPlaced()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ItemId domainId = ItemId.Parse("domain");
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("orders")));
    openSystem.AddRegion(domainId, "Domain", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    RegionMenu menu = NewMenu(CodeScopeRef.ForSystem(), () => true, openSystem, () => new[] { orders });

    // When
    IReadOnlyList<string> whenFree = menu.NodeItems().Select(item => item.Header).ToList();
    openSystem.MoveToRegion(new[] { orders }, domainId, CodeScopeRef.ForSystem(), Array.Empty<RegionPlaceDto>());
    IReadOnlyList<MapMenuItemViewModel> whenPlaced = menu.NodeItems();
    whenPlaced[1].Command.Execute(null);

    // Then
    Assert.Equal(new[] { MapText.MoveToRegion }, whenFree);
    Assert.Equal(new[] { MapText.MoveToRegion, MapText.RemoveFromRegion }, whenPlaced.Select(item => item.Header));
    Assert.Empty(openSystem.Current.Regions.Single().Placements);
  }

  [Fact]
  public void RegionItems_OfferSubRegionItemsOnlyWhereTheyApply()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    CodeScopeRef level = CodeScopeRef.ForSystem();
    ItemId outerId = ItemId.Parse("outer");
    openSystem.AddRegion(outerId, "Outer", null, RegionShape.Circle, false, null, null, null, level, null);
    openSystem.AddRegion(ItemId.Parse("free"), "Free", null, RegionShape.Circle, false, null, outerId, null, level, null);
    openSystem.AddSubRegion(ItemId.Parse("part"), "Part", null, null, outerId, level);

    // When
    IReadOnlyList<string> ofTheOuter = RegionItemsOf(openSystem, "outer", 1);
    IReadOnlyList<string> ofADividedOne = RegionItemsOf(openSystem, "outer", 2);
    IReadOnlyList<string> ofAFreeOne = RegionItemsOf(openSystem, "free", 0);
    IReadOnlyList<string> ofASubRegion = RegionItemsOf(openSystem, "part", 0);

    // Then
    Assert.Equal(new[] { MapText.AddRegion, MapText.AddSubRegion, MapText.MoveToRegion }.Concat(DetailItems), ofTheOuter);
    Assert.Equal(new[] { MapText.AddRegion, MapText.AddSubRegion, MapText.ShareEqually, MapText.MoveToRegion }.Concat(DetailItems), ofADividedOne);
    Assert.Equal(new[] { MapText.AddRegion, MapText.AddSubRegion, MapText.MakeSubRegion, MapText.MoveToRegion, MapText.RemoveFromRegion }.Concat(DetailItems), ofAFreeOne);
    Assert.Equal(new[] { MapText.AddRegion, MapText.AddSubRegion, MapText.MoveToRegion, MapText.RemoveFromRegion }.Concat(DetailItems), ofASubRegion);
  }

  private static IReadOnlyList<string> RegionItemsOf(FakeOpenSystem openSystem, string id, int subRegionsShown)
  {
    CodeBoxRef region = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(ItemId.Parse(id)));
    RegionMenu menu = NewMenu(CodeScopeRef.ForSystem(), () => true, openSystem, () => new[] { region }, subRegionsShown);
    return menu.RegionItems().Select(item => item.Header).ToList();
  }

  [Fact]
  public void NodeItems_WithTheOpenSystemOrNothingPlaceable_AreNone()
  {
    // Given
    CodeBoxRef shop = CodeBoxRef.ForOwner(CodeOwnerRef.ForSystem(ItemId.Parse("shop")));
    RegionMenu menuOfSystem = NewMenu(CodeScopeRef.ForWorld(), () => true, null, () => new[] { shop });
    RegionMenu menuOfOther = NewMenu(CodeScopeRef.ForSystem(), () => true, null, () => null);

    // When / Then
    Assert.Empty(menuOfSystem.NodeItems());
    Assert.Empty(menuOfOther.NodeItems());
  }
}
