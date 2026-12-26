using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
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

  [Fact]
  public async Task OnARegion_StartsAThreadOnIt()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithConnectedRegions();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerComment("Too big?");
    SystemLevelViewModel level = LevelOn(openSystem, dialogs);
    level.Selection.Replace(BoxOf(level, RegionBoxes.KeyOf("domain")));

    // When
    await ((IAsyncRelayCommand)CommentItem(level.BoxMenuItems).Command).ExecuteAsync(null);

    // Then
    NoteTargetRef target = Assert.Single(Assert.Single(openSystem.HeldThreads).Place.Targets);
    Assert.Equal(PlanItemRef.ForRegion(ItemId.Parse("domain")), target.Item);
  }

  [Fact]
  public async Task OnAConnectionBetweenRegions_StartsAThreadOnIt()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithConnectedRegions();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerComment("Why?");
    SystemLevelViewModel level = LevelOn(openSystem, dialogs);
    level.Selection.Replace(Assert.Single(level.Lines));

    // When
    await ((IAsyncRelayCommand)CommentItem(level.LineMenuItems).Command).ExecuteAsync(null);

    // Then
    NoteTargetRef target = Assert.Single(Assert.Single(openSystem.HeldThreads).Place.Targets);
    Assert.Equal(PlanItemRef.ForRegion(ItemId.Parse("ui")), target.Line?.From);
    Assert.Equal(PlanItemRef.ForRegion(ItemId.Parse("domain")), target.Line?.To);
  }

  // The system level under an open plan, where the UI region depends on the Domain region.
  private static FakeOpenSystem ShopWithConnectedRegions()
  {
    FakeOpenSystem openSystem = MapLevelViewModelTests.ShopWithLines(true, ("orders", "billing"));
    CodeBoxDto ui = RegionBoxes.Circle("ui");
    CodeBoxDto domain = RegionBoxes.Circle("domain");
    IntegrationRef link = new IntegrationRef(
      LinkEndRef.ForRegion(ItemId.Parse("ui")),
      ItemId.Parse("dependent-region"),
      LinkEndRef.ForRegion(ItemId.Parse("domain")),
      ItemId.Parse("needed-region"),
      ItemId.Parse("depends-on"));
    CodeLineDto line = new CodeLineDto(ui.Ref, domain.Ref, "Depends On", 1, null, Link: link);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), RegionBoxes.Map(ui, domain) with { Lines = new[] { line } });
    return openSystem;
  }

  internal static SystemLevelViewModel LevelOn(FakeOpenSystem openSystem, ScriptedDialogService? dialogs = null)
  {
    return new SystemLevelViewModel(openSystem, dialogs ?? new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
  }

  internal static MapBoxViewModel BoxOf(MapLevelViewModel level, string key) => level.Boxes.Single(box => box.Key == key);

  internal static MapMenuItemViewModel CommentItem(IReadOnlyList<MapMenuItemViewModel> items) => items.Single(item => item.Header == MapText.Comment);
}
