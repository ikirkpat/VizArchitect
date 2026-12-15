using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class HiddenCallStackTests
{
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
  private static readonly DiffMarksDto OutsideOnlyWithPrimarilyNodes = new DiffMarksDto(false, true, false, true);
  private static readonly DiffMarksDto OutsideEverywhere = new DiffMarksDto(true, true, true, true);
  private static readonly IReadOnlySet<string> NoKeys = new HashSet<string>();

  [Fact]
  public void BroughtBack_AHiddenBoxOnTheCallStack_IsUnhidden_AndItsChildrenOffTheCallStackHidden()
  {
    // Given
    MapBoxViewModel save = Box("M:Shop.Order.Save");
    MapBoxViewModel load = Box("M:Shop.Order.Load");
    MapBoxViewModel order = Box("T:Shop.Order", save, load);
    LevelHiding hiding = Hiding(hiddenKeys: Keys(order));

    // When
    BroughtBackBoxes broughtBack = HiddenCallStack.BroughtBack(new[] { order }, Refs(order, save), RefOf, hiding);

    // Then
    Assert.Equal(Keys(order), broughtBack.UnhiddenKeys);
    Assert.Equal(Keys(load), Keys(broughtBack.NewlyHidden.ToArray()));
  }

  [Fact]
  public void BroughtBack_GoesDownThroughTheCallStackInsideABroughtBackBox_HidingEachOnesOtherChildren()
  {
    // Given
    MapBoxViewModel save = Box("M:Shop.Order.Save");
    MapBoxViewModel load = Box("M:Shop.Order.Load");
    MapBoxViewModel order = Box("T:Shop.Order", save, load);
    MapBoxViewModel invoice = Box("T:Shop.Invoice");
    MapBoxViewModel shop = Box("N:Shop", order, invoice);
    LevelHiding hiding = Hiding(hiddenKeys: Keys(shop));

    // When
    BroughtBackBoxes broughtBack = HiddenCallStack.BroughtBack(new[] { shop }, Refs(shop, order, save), RefOf, hiding);

    // Then
    Assert.Equal(Keys(shop), broughtBack.UnhiddenKeys);
    Assert.Equal(Keys(invoice, load), Keys(broughtBack.NewlyHidden.ToArray()));
  }

  [Fact]
  public void BroughtBack_AHiddenBoxOffTheCallStack_StaysHidden()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order");
    MapBoxViewModel invoice = Box("T:Shop.Invoice");
    LevelHiding hiding = Hiding(hiddenKeys: Keys(order, invoice));

    // When
    BroughtBackBoxes broughtBack = HiddenCallStack.BroughtBack(new[] { order, invoice }, Refs(order), RefOf, hiding);

    // Then
    Assert.Equal(Keys(order), broughtBack.UnhiddenKeys);
  }

  [Fact]
  public void BroughtBack_AShownBoxOnTheCallStack_LeavesItsChildrenShown()
  {
    // Given
    MapBoxViewModel save = Box("M:Shop.Order.Save");
    MapBoxViewModel load = Box("M:Shop.Order.Load");
    MapBoxViewModel order = Box("T:Shop.Order", save, load);
    LevelHiding hiding = Hiding();

    // When
    BroughtBackBoxes broughtBack = HiddenCallStack.BroughtBack(new[] { order }, Refs(order, save), RefOf, hiding);

    // Then
    Assert.True(broughtBack.IsEmpty);
  }

  [Fact]
  public void BroughtBack_ABoxShowOnlyDiffsHides_IsBroughtBackFromIt()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", OutsideEverywhere);
    LevelHiding hiding = Hiding(isDiffsOnly: true);

    // When
    BroughtBackBoxes broughtBack = HiddenCallStack.BroughtBack(new[] { order }, Refs(order), RefOf, hiding);

    // Then
    Assert.Equal(Keys(order), broughtBack.DiffsOnlyKeys);
  }

  [Fact]
  public void BroughtBack_ABoxOnlyPrimarilyNodesHides_StaysOff()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", OutsideOnlyWithPrimarilyNodes);
    LevelHiding hiding = Hiding(isDiffsOnly: true, isPrimarilyNodes: true);

    // When
    BroughtBackBoxes broughtBack = HiddenCallStack.BroughtBack(new[] { order }, Refs(order), RefOf, hiding);

    // Then
    Assert.True(broughtBack.IsEmpty);
  }

  [Fact]
  public void BroughtBack_ARemovedBoxShowRemovedHides_IsBroughtBackFromIt()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", default, new PlanStatusDto(new[] { PlanStatus.Removed }, null));
    LevelHiding hiding = Hiding(isShowingRemoved: false);

    // When
    BroughtBackBoxes broughtBack = HiddenCallStack.BroughtBack(new[] { order }, Refs(order), RefOf, hiding);

    // Then
    Assert.Equal(Keys(order), broughtBack.RemovedKeys);
  }

  [Fact]
  public void BroughtBack_WithAnEmptyCallStack_IsEmpty()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", Box("M:Shop.Order.Save"));
    LevelHiding hiding = Hiding(hiddenKeys: Keys(order));

    // When
    BroughtBackBoxes broughtBack = HiddenCallStack.BroughtBack(new[] { order }, Array.Empty<CodeBoxRef>(), RefOf, hiding);

    // Then
    Assert.True(broughtBack.IsEmpty);
  }

  private static CodeBoxRef? RefOf(MapBoxViewModel box) => box.Node;

  private static CodeBoxRef[] Refs(params MapBoxViewModel[] boxes) => boxes.Select(box => box.Node!.Value).ToArray();

  private static IReadOnlySet<string> Keys(params MapBoxViewModel[] boxes) => boxes.Select(box => box.Key).ToHashSet();

  private static LevelHiding Hiding(
    IReadOnlySet<string>? hiddenKeys = null,
    bool isDiffsOnly = false,
    bool isPrimarilyNodes = false,
    bool isShowingRemoved = true)
  {
    return new LevelHiding(
      hiddenKeys ?? NoKeys,
      isDiffsOnly,
      isPrimarilyNodes,
      isShowingRemoved,
      NoKeys,
      NoKeys);
  }

  // A code box, open with these children when it has any.
  private static MapBoxViewModel Box(string key, params MapBoxViewModel[] children) => Box(key, default, null, children);

  private static MapBoxViewModel Box(string key, DiffMarksDto diffMarks, PlanStatusDto? planStatus = null, params MapBoxViewModel[] children)
  {
    CodeBoxDto dto = DtoOf(key, diffMarks, planStatus, children.Select(DtoOfBox).ToArray());
    return MapBoxViewModel.ForCode(dto);
  }

  private static CodeBoxDto DtoOfBox(MapBoxViewModel box)
  {
    CodeBoxDto[] children = box.Children.Select(DtoOfBox).ToArray();
    return DtoOf(box.Node!.Value.Key!.Value, box.DiffMarks, box.PlanStatus, children);
  }

  private static CodeBoxDto DtoOf(string key, DiffMarksDto diffMarks, PlanStatusDto? planStatus, CodeBoxDto[] children)
  {
    CodeBoxRef box = CodeBoxRef.ForNode(Api, CodeKey.Parse(key));
    bool isOpen = children.Length > 0;
    return new CodeBoxDto(box, key, "«box»", CodeNodeKind.Type, CodeOwnership.Viewed, true, isOpen, false, children, null, null, false, PlanStatus: planStatus, DiffMarks: diffMarks);
  }
}
