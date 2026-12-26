using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Finding;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;
using static VizArchitect.Core.Tests.Planning.OverlayMergeTests;

namespace VizArchitect.Core.Tests.Finding;

public class ItemFinderTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ItemId.Parse("api"));

  [Fact]
  public void Find_BlankSearch_FindsNothing()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    IReadOnlyList<FoundItem> found = Find(system, "  ", null, true);

    // Then
    Assert.Empty(found);
  }

  [Fact]
  public void Find_FromTheSystemsOwnScope_FindsWhatItsLevelShows()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    IReadOnlyList<FoundItem> found = Find(system, "ORDER", CodeScope.ForSystem(), false);

    // Then
    IReadOnlyList<FoundItem> foundWithNoScope = Find(system, "ORDER", null, false);
    Assert.NotEmpty(found);
    Assert.Equal(foundWithNoScope.Select(item => (item.Name, item.Place)), found.Select(item => (item.Name, item.Place)));
  }

  [Fact]
  public void Find_OnACodeLevel_TellsTheLevelsOwnItemsFromTheOnesNestedInIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    CodeScope shop = CodeScope.ForBox(new CodeBoxKey(Api, CodeKey.Parse("N:Shop")));

    // When
    IReadOnlyList<FoundItem> found = Find(system, "ORDER", shop, false);

    // Then
    Assert.Equal(FoundPlace.CurrentLevel, found.Single(item => item.Name == "Orders").Place);
    Assert.Equal(FoundPlace.InsideCurrentLevel, found.Single(item => item.Name == "Order").Place);
  }

  [Fact]
  public void Find_OrdersByHowMuchOfTheNameTheSearchCovers_ThenByPlace()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    CodeScope shop = CodeScope.ForBox(new CodeBoxKey(Api, CodeKey.Parse("N:Shop")));

    // When
    IReadOnlyList<FoundItem> found = Find(system, "order", shop, true);

    // Then
    List<string> names = found.Select(item => item.Name).ToList();
    Assert.Equal("Order", names[0]);
    Assert.True(names.IndexOf("Orders") < names.IndexOf("Orders API"));
    Assert.Equal(100, ItemFinder.MatchPercentOf("order", "Order"));
    Assert.Equal(50, ItemFinder.MatchPercentOf("ord", "Orders"));
  }

  [Fact]
  public void Find_SameMatch_KeepsThisLevelBeforeInsideItBeforeElsewhere()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    GiveCoreCode(system);
    CodeScope shop = CodeScope.ForBox(new CodeBoxKey(Api, CodeKey.Parse("N:Shop")));

    // When
    IReadOnlyList<FoundItem> found = Find(system, "o", shop, true);

    // Then
    List<FoundItem> sameMatch = found.Where(item => item.Name.Length == 5).ToList();
    Assert.Equal(sameMatch.OrderBy(item => item.Place).Select(item => item.Name), sameMatch.Select(item => item.Name));
  }

  [Fact]
  public void Find_ItemsElsewhere_OnlyWhenSearchingTheEntireSystem()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    GiveCoreCode(system);
    CodeScope api = CodeScope.ForBox(new CodeBoxKey(Api, null));

    // When
    IReadOnlyList<FoundItem> withoutSystem = Find(system, "store", api, false);
    IReadOnlyList<FoundItem> withSystem = Find(system, "store", api, true);

    // Then
    Assert.Empty(withoutSystem);
    FoundItem store = Assert.Single(withSystem);
    Assert.Equal("Store", store.Name);
    Assert.Equal(FoundPlace.ElsewhereInSystem, store.Place);
  }

  [Fact]
  public void Find_GivesEachItemsContextFromItsComponentDown_AndItsKind()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    FoundItem order = Assert.Single(Find(system, "order", null, false), item => item.Name == "Order");

    // Then
    Assert.Equal(new[] { "Orders", "Orders API", "Shop", "Orders" }, order.Context);
    Assert.Equal("«class»", order.KindLabel);
  }

  [Fact]
  public void Find_GivesTheLevelToOpenAndTheBoxToSelect()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    IReadOnlyList<FoundItem> found = Find(system, "order", null, false);

    // Then
    FoundItem component = found.Single(item => item.Name == "Orders" && item.Context.Count == 0);
    Assert.Null(component.Level);
    Assert.Equal(OrdersId, component.ItemId);
    FoundItem buildUnit = found.Single(item => item.Name == "Orders API");
    Assert.Equal(CodeScope.ForComponent(OrdersId), buildUnit.Level);
    Assert.Equal(ItemId.Parse("api"), buildUnit.ItemId);
    FoundItem type = found.Single(item => item.Name == "Order");
    Assert.Equal(CodeScope.ForBox(new CodeBoxKey(Api, CodeKey.Parse("N:Shop.Orders"))), type.Level);
    Assert.Equal(new CodeBoxKey(Api, CodeKey.Parse("T:Shop.Orders.Order")), type.Box);
  }

  [Fact]
  public void Find_OnTheSystemLevel_ComponentsAreTheCurrentLevel_AndEverythingElseIsInsideIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    IReadOnlyList<FoundItem> found = Find(system, "orders", null, false);

    // Then
    Assert.Equal(FoundPlace.CurrentLevel, found[0].Place);
    Assert.Equal("Orders", found[0].Name);
    Assert.All(found.Skip(1), item => Assert.Equal(FoundPlace.InsideCurrentLevel, item.Place));
    Assert.Contains(found, item => item.Name == "Orders API");
    Assert.Contains(found, item => item.Name == "Orders Core");
  }

  [Fact]
  public void Find_OnAComponentLevel_BuildUnitsAreTheCurrentLevel_AndTheirCodeIsInsideIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    IReadOnlyList<FoundItem> found = Find(system, "o", CodeScope.ForComponent(OrdersId), false);

    // Then
    Assert.Equal(new[] { "Orders API", "Orders Core" }, found.Where(item => item.Place == FoundPlace.CurrentLevel).Select(item => item.Name));
    Assert.Contains(found, item => item.Name == "Root" && item.Place == FoundPlace.InsideCurrentLevel);
    Assert.DoesNotContain(found, item => item.Name == "Orders" && item.Context.Count == 0);
  }

  [Fact]
  public void Find_LeavesOutExternalPackages()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    GiveJsonPackage(system);

    // When
    IReadOnlyList<FoundItem> found = Find(system, "json", null, true);

    // Then
    Assert.Empty(found);
  }

  [Fact]
  public void Find_WithFolderGrouping_PlacesResultsInFolders()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();

    // When
    IReadOnlyList<FoundItem> found = Find(system, "order", null, false, CodeGrouping.Folder);

    // Then
    FoundItem order = found.Single(item => item.Name == "Order");
    Assert.Equal(new[] { "Orders", "Orders API", "Orders", "Order.cs" }, order.Context);
    Assert.DoesNotContain(found, item => item.KindLabel == "«namespace»");
  }

  [Fact]
  public void Find_UnderAPlan_FindsNewItemsWithTheirKind()
  {
    // Given
    PlanEntry added = PlanEntry.For(PlanItemRef.ForComponent(ItemId.Parse("billing")), PlanEntryChange.Added, Fields((PlanFields.Name, "Billing")));
    PlannedSystem planned = OverlayMerge.Build(SystemWithApiCode(), PlanWith(added));

    // When
    IReadOnlyList<FoundItem> found = Find(planned.Shown, "billing", null, true);
    FoundItem order = Find(planned.Shown, "order", null, true).Single(item => item.Name == "Order");

    // Then
    Assert.Equal("Billing", Assert.Single(found).Name);
    Assert.Equal(CodeNodeKind.Type, order.Kind);
  }

  [Fact]
  public void Find_WithKinds_KeepsOnlyThoseKinds()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    CodeIndex index = new CodeIndex(system);
    ItemKind[] componentsOnly = new[] { ItemKind.Component };

    // When
    IReadOnlyList<FoundItem> found = ItemFinder.Find(system, index, "o", null, true, CodeGrouping.Namespace, componentsOnly);

    // Then
    FoundItem orders = Assert.Single(found);
    Assert.Equal(OrdersId, orders.ItemId);
  }

  private static IReadOnlyList<FoundItem> Find(
    SoftwareSystem system,
    string search,
    CodeScope? scope,
    bool searchesEntireSystem,
    CodeGrouping grouping = CodeGrouping.Namespace)
  {
    CodeIndex index = new CodeIndex(system);
    return ItemFinder.Find(system, index, search, scope, searchesEntireSystem, grouping);
  }
}
