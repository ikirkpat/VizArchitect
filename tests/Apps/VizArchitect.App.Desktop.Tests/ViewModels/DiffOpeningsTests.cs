using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class DiffOpeningsTests
{
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));

  [Fact]
  public void KeptOf_AnOpenedBoxWithAShownChild_IsKept()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", Box("M:Shop.Order.Save"));

    // When
    IReadOnlyList<CodeBoxRef> kept = DiffOpenings.KeptOf(new[] { order }, new[] { order.Node!.Value }, NothingHidden);

    // Then
    Assert.Equal(new[] { order.Node!.Value }, kept);
  }

  [Fact]
  public void KeptOf_AnOpenedBoxWhoseChildrenAreAllHidden_IsDropped()
  {
    // Given
    MapBoxViewModel save = Box("M:Shop.Order.Save");
    MapBoxViewModel order = Box("T:Shop.Order", save);

    // When
    IReadOnlyList<CodeBoxRef> kept = DiffOpenings.KeptOf(new[] { order }, new[] { order.Node!.Value }, Hides(save));

    // Then
    Assert.Empty(kept);
  }

  [Fact]
  public void KeptOf_AnOpenedBoxThatIsHidden_IsDropped_WithEverythingInsideIt()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", Box("M:Shop.Order.Save"));
    MapBoxViewModel orders = Box("N:Shop.Orders", order);

    // When
    IReadOnlyList<CodeBoxRef> kept = DiffOpenings.KeptOf(new[] { orders }, new[] { orders.Node!.Value, order.Node!.Value }, Hides(orders));

    // Then
    Assert.Empty(kept);
  }

  [Fact]
  public void KeptOf_AnOpenedBoxInsideADroppedBox_IsDropped()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", Box("M:Shop.Order.Save"));
    MapBoxViewModel orders = Box("N:Shop.Orders", order);
    MapBoxViewModel shop = Box("N:Shop", orders);
    CodeBoxRef[] opened = { shop.Node!.Value, order.Node!.Value };

    // When
    IReadOnlyList<CodeBoxRef> kept = DiffOpenings.KeptOf(new[] { shop }, opened, Hides(orders));

    // Then
    Assert.Empty(kept);
  }

  [Fact]
  public void KeptOf_AnOpenedBoxInsideABoxThatWasAlreadyOpen_IsKept()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", Box("M:Shop.Order.Save"));
    MapBoxViewModel orders = Box("N:Shop.Orders", order);

    // When
    IReadOnlyList<CodeBoxRef> kept = DiffOpenings.KeptOf(new[] { orders }, new[] { order.Node!.Value }, NothingHidden);

    // Then
    Assert.Equal(new[] { order.Node!.Value }, kept);
  }

  private static bool NothingHidden(MapBoxViewModel box) => false;

  private static Func<MapBoxViewModel, bool> Hides(params MapBoxViewModel[] boxes)
  {
    HashSet<string> keys = boxes.Select(box => box.Key).ToHashSet();
    return box => keys.Contains(box.Key);
  }

  // A code box, open with these children when it has any.
  private static MapBoxViewModel Box(string key, params MapBoxViewModel[] children)
  {
    CodeBoxDto dto = DtoOf(key, children.Select(DtoOfBox).ToArray());
    return MapBoxViewModel.ForCode(dto);
  }

  private static CodeBoxDto DtoOfBox(MapBoxViewModel box)
  {
    CodeBoxDto[] children = box.Children.Select(DtoOfBox).ToArray();
    return DtoOf(box.Node!.Value.Key!.Value, children);
  }

  private static CodeBoxDto DtoOf(string key, CodeBoxDto[] children)
  {
    CodeBoxRef box = CodeBoxRef.ForNode(Api, CodeKey.Parse(key));
    bool isOpen = children.Length > 0;
    return new CodeBoxDto(box, key, "«box»", CodeNodeKind.Type, CodeOwnership.Viewed, true, isOpen, false, children, null, null, false);
  }
}
