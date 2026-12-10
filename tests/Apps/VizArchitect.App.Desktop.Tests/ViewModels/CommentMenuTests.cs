using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CommentMenuTests
{
  [Fact]
  public void BoxItems_PlanOpen_HasComment()
  {
    // Given
    SystemLevelViewModel level = LevelOn(MapLevelViewModelTests.ShopWithLines(true, ("orders", "billing")));

    // When
    level.Selection.Replace(BoxOf(level, "orders"));

    // Then
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.Comment);
  }

  [Fact]
  public void BoxItems_NoPlan_HasNoComment()
  {
    // Given
    SystemLevelViewModel level = LevelOn(MapLevelViewModelTests.ShopWithLines(false, ("orders", "billing")));

    // When
    level.Selection.Replace(BoxOf(level, "orders"));

    // Then
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.Comment);
  }

  [Fact]
  public void LineItems_PlanOpen_HasComment()
  {
    // Given
    SystemLevelViewModel level = LevelOn(MapLevelViewModelTests.ShopWithLines(true, ("orders", "billing")));

    // When
    level.Selection.Replace(Assert.Single(level.Lines));

    // Then
    Assert.Contains(level.LineMenuItems, item => item.Header == MapText.Comment);
  }

  [Fact]
  public void SelectionItems_PlanOpen_HasComment()
  {
    // Given
    SystemLevelViewModel level = LevelOn(MapLevelViewModelTests.ShopWithLines(true, ("orders", "billing")));

    // When
    level.Selection.Replace(new[] { "orders", "billing" }, level.Lines);

    // Then
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.Comment);
  }

  [Fact]
  public void MapItems_PlanOpen_HasComment()
  {
    // Given
    SystemLevelViewModel level = LevelOn(MapLevelViewModelTests.ShopWithLines(true, ("orders", "billing")));

    // When
    IReadOnlyList<MapMenuItemViewModel> items = level.MapMenuItems;

    // Then
    Assert.Contains(items, item => item.Header == MapText.Comment);
  }

  [Fact]
  public void BoxItems_ReadOnly_StillHasComment()
  {
    // Given
    FakeOpenSystem openSystem = MapLevelViewModelTests.ShopWithLines(true, ("orders", "billing"));
    openSystem.LockBy(Core.Api.EditLockHolder.CliSession, DateTimeOffset.UnixEpoch);
    SystemLevelViewModel level = LevelOn(openSystem);

    // When
    level.Selection.Replace(BoxOf(level, "orders"));

    // Then
    MapMenuItemViewModel comment = Assert.Single(level.BoxMenuItems, item => item.Header == MapText.Comment);
    Assert.True(comment.Command.CanExecute(null));
  }

  internal static SystemLevelViewModel LevelOn(FakeOpenSystem openSystem, ScriptedDialogService? dialogs = null)
  {
    return new SystemLevelViewModel(openSystem, dialogs ?? new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
  }

  internal static MapBoxViewModel BoxOf(MapLevelViewModel level, string key) => level.Boxes.Single(box => box.Key == key);

  internal static MapMenuItemViewModel CommentItem(IReadOnlyList<MapMenuItemViewModel> items) => items.Single(item => item.Header == MapText.Comment);
}
