using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class LevelHidingTests
{
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
  private static readonly DiffMarksDto OutsideOnlyWithPrimarilyNodes = new DiffMarksDto(false, true, false, true);
  private static readonly DiffMarksDto OutsideEverywhere = new DiffMarksDto(true, true, true, true);
  private static readonly IReadOnlySet<string> NoKeys = new HashSet<string>();

  [Fact]
  public void IsHiddenByHide_ForABoxInHidesList_IsTrue()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", default);
    LevelHiding hiding = Hiding(hiddenKeys: Keys(order));

    // When
    bool isHidden = hiding.IsHiddenByHide(order);

    // Then
    Assert.True(isHidden);
  }

  [Fact]
  public void IsHiddenByDiffsOnlyItself_ForABoxOutsideOnlyWithPrimarilyNodes_IsFalse()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", OutsideOnlyWithPrimarilyNodes);
    LevelHiding hiding = Hiding(isDiffsOnly: true, isPrimarilyNodes: true);

    // When
    bool isHidden = hiding.IsHiddenByDiffsOnlyItself(order);

    // Then
    Assert.True(hiding.IsHiddenByDiffsOnly(order));
    Assert.False(isHidden);
  }

  [Fact]
  public void IsHiddenByDiffsOnlyItself_ForABoxOutsideWithoutPrimarilyNodes_IsTrue()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", OutsideEverywhere);
    LevelHiding hiding = Hiding(isDiffsOnly: true, isPrimarilyNodes: true);

    // When
    bool isHidden = hiding.IsHiddenByDiffsOnlyItself(order);

    // Then
    Assert.True(isHidden);
  }

  [Fact]
  public void IsHiddenByDiffsOnlyItself_ForABoxBroughtBackByHand_IsFalse()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", OutsideEverywhere);
    LevelHiding hiding = Hiding(isDiffsOnly: true, shownByHand: Keys(order));

    // When
    bool isHidden = hiding.IsHiddenByDiffsOnlyItself(order);

    // Then
    Assert.False(isHidden);
  }

  [Fact]
  public void With_TakesTheUnhiddenKeysOutOfHidesList_AndPutsTheNewlyHiddenIn()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", default);
    MapBoxViewModel invoice = Box("T:Shop.Invoice", default);
    LevelHiding hiding = Hiding(hiddenKeys: Keys(order));
    BroughtBackBoxes broughtBack = new BroughtBackBoxes(Keys(order), NoKeys, NoKeys, new[] { invoice });

    // When
    LevelHiding after = hiding.With(broughtBack);

    // Then
    Assert.False(after.IsHidden(order));
    Assert.True(after.IsHidden(invoice));
    Assert.True(hiding.IsHidden(order));
  }

  [Fact]
  public void With_BringsBackTheDiffsOnlyAndRemovedKeys()
  {
    // Given
    MapBoxViewModel order = Box("T:Shop.Order", OutsideEverywhere);
    MapBoxViewModel invoice = Box("T:Shop.Invoice", default, Removed());
    LevelHiding hiding = Hiding(isDiffsOnly: true, isShowingRemoved: false);
    BroughtBackBoxes broughtBack = new BroughtBackBoxes(NoKeys, Keys(order), Keys(invoice), Array.Empty<MapBoxViewModel>());

    // When
    LevelHiding after = hiding.With(broughtBack);

    // Then
    Assert.False(after.IsHidden(order));
    Assert.False(after.IsHidden(invoice));
  }

  private static LevelHiding Hiding(
    IReadOnlySet<string>? hiddenKeys = null,
    bool isDiffsOnly = false,
    bool isPrimarilyNodes = false,
    bool isShowingRemoved = true,
    IReadOnlySet<string>? shownByHand = null)
  {
    return new LevelHiding(
      hiddenKeys ?? NoKeys,
      isDiffsOnly,
      isPrimarilyNodes,
      isShowingRemoved,
      shownByHand ?? NoKeys,
      NoKeys);
  }

  private static IReadOnlySet<string> Keys(params MapBoxViewModel[] boxes) => boxes.Select(box => box.Key).ToHashSet();

  private static PlanStatusDto Removed() => new PlanStatusDto(new[] { PlanStatus.Removed }, null);

  private static MapBoxViewModel Box(string key, DiffMarksDto diffMarks, PlanStatusDto? planStatus = null)
  {
    CodeBoxRef box = CodeBoxRef.ForNode(Api, CodeKey.Parse(key));
    CodeBoxDto dto = new CodeBoxDto(box, key, "«box»", CodeNodeKind.Type, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false, PlanStatus: planStatus, DiffMarks: diffMarks);
    return MapBoxViewModel.ForCode(dto);
  }
}
