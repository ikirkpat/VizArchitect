using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class ShowHiddenDialogViewModelTests
{
  [Fact]
  public void Matches_AtFirst_AreEveryHiddenBox()
  {
    // Given
    SystemLevelViewModel level = LevelWithHidden("Orders", "Billing", "Order History");

    // When
    ShowHiddenDialogViewModel dialog = new ShowHiddenDialogViewModel(level);

    // Then
    Assert.Equal(new[] { "Orders", "Billing", "Order History" }, dialog.Matches.Select(match => match.Name));
  }

  [Fact]
  public void SearchText_KeepsOnlyBoxesWhoseTextHasIt_IgnoringCase()
  {
    // Given
    SystemLevelViewModel level = LevelWithHidden("Orders", "Billing", "Order History");
    ShowHiddenDialogViewModel dialog = new ShowHiddenDialogViewModel(level);

    // When
    dialog.SearchText = "rDeR";

    // Then
    Assert.Equal(new[] { "Orders", "Order History" }, dialog.Matches.Select(match => match.Name));
  }

  [Fact]
  public void SearchText_MatchesTheMiddleOfAName()
  {
    // Given
    SystemLevelViewModel level = LevelWithHidden("Orders", "Billing", "Order History");
    ShowHiddenDialogViewModel dialog = new ShowHiddenDialogViewModel(level);

    // When
    dialog.SearchText = "ill";

    // Then
    Assert.Equal("Billing", Assert.Single(dialog.Matches).Name);
  }

  [Fact]
  public void Show_ShowsThePickedBoxesRightAwayAndDropsThemFromTheList()
  {
    // Given
    SystemLevelViewModel level = LevelWithHidden("Orders", "Billing", "Order History");
    ShowHiddenDialogViewModel dialog = new ShowHiddenDialogViewModel(level);
    dialog.SearchText = "order";
    List<HiddenBoxViewModel> picked = dialog.Matches.ToList();

    // When
    dialog.Show(picked);

    // Then
    Assert.Equal(new[] { "Orders", "Order History" }, level.Boxes.Select(box => box.Name));
    Assert.Empty(dialog.Matches);
    Assert.Equal("Billing", Assert.Single(level.HiddenBoxes).Name);
  }

  [Fact]
  public void PickingABoxHiddenByDiffsOnly_ShowsItWhileDiffsOnlyStaysOn()
  {
    // Given
    FakeOpenSystem openSystem = MapLevelViewModelTests.ShopWithBillingOutsideTheDiffs();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsDiffsOnly = true;
    ShowHiddenDialogViewModel dialog = new ShowHiddenDialogViewModel(level);
    HiddenBoxViewModel billing = Assert.Single(dialog.Matches);

    // When
    dialog.Show(new[] { billing });
    level.Refresh();

    // Then
    Assert.True(level.IsDiffsOnly);
    Assert.Contains(level.Boxes, box => box.Key == billing.Key);
    Assert.Empty(level.HiddenBoxes);
  }

  private static SystemLevelViewModel LevelWithHidden(params string[] names)
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    foreach (string name in names)
    {
      string id = name.ToLowerInvariant().Replace(' ', '-');
      openSystem.AddComponent(ItemId.Parse(id), name, null);
    }

    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    while (level.Boxes.Count > 0)
    {
      level.Selection.Replace(level.Boxes[0]);
      level.HideCommand.Execute(null);
    }

    return level;
  }
}
