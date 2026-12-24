using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RegionMenuTests
{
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

  private static RegionMenu NewMenu(CodeScopeRef? level, Func<bool> canEdit)
  {
    MapActivity activity = new MapActivity(new InlineBackgroundRunner());

    return new RegionMenu(FakeOpenSystem.NewSystem(), new ScriptedDialogService(), activity, () => level, () => null, canEdit);
  }
}
