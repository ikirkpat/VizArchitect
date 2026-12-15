using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class EverythingElseTests
{
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));

  [Fact]
  public void BoxesToHide_KeepsTheSelectedBox_ItsHolders_AndItsContents()
  {
    // Given
    MapBoxViewModel save = Box("M:Shop.Order.Save");
    MapBoxViewModel order = Box("T:Shop.Order", save);
    MapBoxViewModel shop = Box("N:Shop", order);

    // When
    IReadOnlyList<MapBoxViewModel> toHide = EverythingElse.BoxesToHide(new[] { shop }, KeysOf(order));

    // Then
    Assert.Empty(toHide);
  }

  [Fact]
  public void BoxesToHide_HidesTheSiblingsInsideAHolder()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order");
    MapBoxViewModel root = Box("T:Shop.Root");
    MapBoxViewModel shop = Box("N:Shop", order, root);

    // When
    IReadOnlyList<MapBoxViewModel> toHide = EverythingElse.BoxesToHide(new[] { shop }, KeysOf(order));

    // Then
    Assert.Equal(new[] { root.Key }, toHide.Select(box => box.Key));
  }

  [Fact]
  public void BoxesToHide_GivesOnlyTheTopMostBoxOfAHiddenBranch()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order");
    MapBoxViewModel run = Box("M:Billing.Root.Run");
    MapBoxViewModel billing = Box("N:Billing", Box("T:Billing.Root", run));

    // When
    IReadOnlyList<MapBoxViewModel> toHide = EverythingElse.BoxesToHide(new[] { order, billing }, KeysOf(order));

    // Then
    Assert.Equal(new[] { billing.Key }, toHide.Select(box => box.Key));
  }

  [Fact]
  public void BoxesToHide_WithTwoSelectedBoxesInDifferentBranches_KeepsBoth()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order");
    MapBoxViewModel root = Box("T:Shop.Root");
    MapBoxViewModel invoice = Box("T:Billing.Invoice");
    MapBoxViewModel shop = Box("N:Shop", order, root);
    MapBoxViewModel billing = Box("N:Billing", invoice);

    // When
    IReadOnlyList<MapBoxViewModel> toHide = EverythingElse.BoxesToHide(new[] { shop, billing }, KeysOf(order, invoice));

    // Then
    Assert.Equal(new[] { root.Key }, toHide.Select(box => box.Key));
  }

  private static IReadOnlySet<string> KeysOf(params MapBoxViewModel[] boxes) => boxes.Select(box => box.Key).ToHashSet();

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
