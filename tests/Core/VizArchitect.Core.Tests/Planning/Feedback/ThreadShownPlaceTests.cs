using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.CodeMaps;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning.Feedback;

public class ThreadShownPlaceTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly PlanItemRef Orders = PlanItemRef.ForComponent(OrdersId);
  private static readonly PlanItemRef ApiBuildUnit = PlanItemRef.ForBuildUnit(OrdersId, ApiId);
  private static readonly PlanItemRef ShopNamespace = PlanItemRef.ForCode(ItemKind.Namespace, Api, CodeKey.Parse("N:Shop"));
  private static readonly PlanItemRef OrdersNamespace = PlanItemRef.ForCode(ItemKind.Namespace, Api, CodeKey.Parse("N:Shop.Orders"));
  private static readonly PlanItemRef Order = PlanItemRef.ForCode(ItemKind.Type, Api, CodeKey.Parse("T:Shop.Orders.Order"));
  private static readonly PlanItemRef Root = PlanItemRef.ForCode(ItemKind.Type, Api, CodeKey.Parse("T:Shop.Root"));

  [Fact]
  public void For_ATypeTarget_IsItsParentScope()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    ThreadPlace place = ThreadPlace.OnItems(new[] { NoteTarget.ForItem(Order) });

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system);

    // Then
    Assert.Equal(OrdersNamespace, shownIn);
  }

  [Fact]
  public void For_ATypeTarget_InAFolderView_IsItsFile()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    NoteTarget orderTarget = NoteTarget.ForItem(Order);
    ThreadPlace place = ThreadPlace.OnItems(new[] { orderTarget });
    CodeKey orderFileKey = CodeKey.Parse("file:Orders/Order.cs");
    PlanItemRef orderFile = PlanItemRef.ForCode(ItemKind.CodeFile, Api, orderFileKey);

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system, CodeGrouping.Folder);

    // Then
    Assert.Equal(orderFile, shownIn);
  }

  [Fact]
  public void For_AComponentTarget_IsTheSystem()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    ThreadPlace place = ThreadPlace.OnItems(new[] { NoteTarget.ForItem(Orders) });

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system);

    // Then
    Assert.Equal(PlanItemRef.ForSystem(ShopId), shownIn);
  }

  [Fact]
  public void For_ABuildUnitTarget_IsItsComponent()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    ThreadPlace place = ThreadPlace.OnItems(new[] { NoteTarget.ForItem(ApiBuildUnit) });

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system);

    // Then
    Assert.Equal(Orders, shownIn);
  }

  [Fact]
  public void For_AnExternalSystemTarget_IsTheWorldView()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    system.AddExternalSystem(ItemId.Parse("stripe"), "Stripe", null);
    PlanItemRef stripe = PlanItemRef.ForExternalSystem(ItemId.Parse("stripe"));
    ThreadPlace place = ThreadPlace.OnItems(new[] { NoteTarget.ForItem(stripe) });

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system);

    // Then
    Assert.Null(shownIn);
  }

  [Fact]
  public void For_ALineTarget_IsItsEndsNearestSharedParent()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    NoteLine orderToRoot = new NoteLine(Order, Root, null);
    ThreadPlace place = ThreadPlace.OnItems(new[] { NoteTarget.ForLine(orderToRoot) });

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system);

    // Then
    Assert.Equal(ShopNamespace, shownIn);
  }

  [Fact]
  public void For_ALineBetweenSiblings_IsTheirParent()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    NoteLine ordersNamespaceToRoot = new NoteLine(OrdersNamespace, Root, null);
    ThreadPlace place = ThreadPlace.OnItems(new[] { NoteTarget.ForLine(ordersNamespaceToRoot) });

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system);

    // Then
    Assert.Equal(ShopNamespace, shownIn);
  }

  [Fact]
  public void For_AFlowStepTarget_IsItsMember()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    CodeKey save = CodeKey.Parse("M:Shop.Orders.Order.Save");
    PlanItemRef step = PlanItemRef.ForFlowStep(Api, save, "0");
    ThreadPlace place = ThreadPlace.OnItems(new[] { NoteTarget.ForItem(step) });

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system);

    // Then
    Assert.Equal(PlanItemRef.ForCode(ItemKind.Member, Api, save), shownIn);
  }

  [Fact]
  public void For_SeveralTargets_UsesTheFirst()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    ThreadPlace place = ThreadPlace.OnItems(new[] { NoteTarget.ForItem(ApiBuildUnit), NoteTarget.ForItem(Order) });

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system);

    // Then
    Assert.Equal(Orders, shownIn);
  }

  [Fact]
  public void For_AnInsideComment_IsItsScope()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    ThreadPlace place = ThreadPlace.InsideOf(ApiBuildUnit);

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system);

    // Then
    Assert.Equal(ApiBuildUnit, shownIn);
  }

  [Fact]
  public void For_AWorldViewComment_IsTheWorldView()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    ThreadPlace place = ThreadPlace.InsideWorld();

    // When
    PlanItemRef? shownIn = ThreadShownPlace.For(place, system);

    // Then
    Assert.Null(shownIn);
  }

  [Fact]
  public void For_ARegionTarget_IsTheLevelItsDrawnOn()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    ItemId domainId = ItemId.Parse("domain");
    ItemId worldwideId = ItemId.Parse("worldwide");
    MapLevelKey ordersLevel = MapLevelKey.ForComponent(Orders.Id!);
    Region domain = new Region(domainId, "Domain", RegionColor.Parse("#F8BBD0"), ordersLevel) { Shape = RegionShape.Circle };
    system.AddRegion(domain);
    system.AddRegion(domain with { Id = worldwideId, Name = "Worldwide", Home = MapLevelKey.ForWorld() });
    NoteTarget region = NoteTarget.ForItem(PlanItemRef.ForRegion(domainId));
    NoteTarget line = NoteTarget.ForLine(new NoteLine(ApiBuildUnit, PlanItemRef.ForRegion(domainId), null));
    NoteTarget onTheWorld = NoteTarget.ForItem(PlanItemRef.ForRegion(worldwideId));

    // When
    PlanItemRef?[] shownIn = new[] { region, line, onTheWorld }
      .Select(target => ThreadShownPlace.For(ThreadPlace.OnItems(new[] { target }), system))
      .ToArray();

    // Then
    Assert.Equal(new[] { Orders, Orders, null }, shownIn);
  }
}
