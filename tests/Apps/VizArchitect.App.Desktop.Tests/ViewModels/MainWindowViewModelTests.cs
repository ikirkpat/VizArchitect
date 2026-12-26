using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MainWindowViewModelTests
{
  [Fact]
  public async Task FitToViewAndResetLayout_CanRunOnlyWithASystemOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    bool couldFitWithNoSystem = viewModel.Primary.FitToViewCommand.CanExecute(null);
    bool couldResetWithNoSystem = viewModel.Primary.ResetLayoutCommand.CanExecute(null);

    // When
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);

    // Then
    Assert.False(couldFitWithNoSystem);
    Assert.False(couldResetWithNoSystem);
    Assert.True(viewModel.Primary.FitToViewCommand.CanExecute(null));
    Assert.True(viewModel.Primary.ResetLayoutCommand.CanExecute(null));
  }

  [Fact]
  public async Task CloseTab_OneOfTwo_ClosesItAndShowsTheOther()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    SystemMapViewModel map = viewModel.Primary.Map!;
    MapTabViewModel first = map.Tabs.Active;
    map.Navigator.Open(MapPlace.World, OpenWay.NewTabInFront);

    // When
    viewModel.Primary.CloseTabCommand.Execute(null);

    // Then
    Assert.Same(first, Assert.Single(map.Tabs.Tabs));
    Assert.IsType<SystemLevelViewModel>(map.Level);
  }

  [Fact]
  public async Task CloseTab_LastTabInPrimary_ExitsThroughTheSession()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);
    int closeRequests = 0;
    viewModel.CloseRequested += (sender, args) => closeRequests++;

    // When
    viewModel.Primary.CloseTabCommand.Execute(null);

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.Equal(0, closeRequests);
    Assert.Single(viewModel.Primary.Map!.Tabs.Tabs);
  }

  [Fact]
  public async Task SplitTab_MovesTheTabToANewWindow()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    SystemMapViewModel map = viewModel.Primary.Map!;
    MapTabViewModel first = map.Tabs.Active;
    map.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabViewModel world = map.Tabs.Tabs[1];

    // When
    viewModel.Primary.SplitTabCommand.Execute(world);

    // Then
    Assert.Same(first, Assert.Single(map.Tabs.Tabs));
    Assert.IsType<SystemLevelViewModel>(map.Level);
    MainWindowViewModel opened = viewModel.Windows[1];
    Assert.IsType<WorldLevelViewModel>(opened.Map!.Level);
  }

  [Fact]
  public async Task CloseOtherTabs_KeepsOnlyThatTab()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    SystemMapViewModel map = viewModel.Primary.Map!;
    map.Navigator.Open(MapPlace.World, OpenWay.NewTabBehind);
    MapTabViewModel world = map.Tabs.Tabs[1];

    // When
    viewModel.Primary.CloseOtherTabsCommand.Execute(world);

    // Then
    Assert.Same(world, Assert.Single(map.Tabs.Tabs));
    Assert.IsType<WorldLevelViewModel>(map.Level);
  }

  [Fact]
  public async Task FitToViewAndResetLayout_AskTheLevelShown()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    List<MapViewRequest> requests = new List<MapViewRequest>();
    viewModel.Primary.Map!.Level.ViewRequested += (sender, request) => requests.Add(request);

    dialogs.AnswerConfirm(true);

    // When
    viewModel.Primary.FitToViewCommand.Execute(null);
    await viewModel.Primary.ResetLayoutCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { MapViewRequest.FitToView, MapViewRequest.ResetLayout }, requests);
  }

  [Theory]
  [InlineData(true, true)]
  [InlineData(false, false)]
  public async Task ResetLayout_WhileReadOnlyOrWithRegionsOff_ResetsOnlyNodes(bool isReadOnly, bool isShowingRegions)
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    SystemMapViewModel map = viewModel.Primary.Map!;
    FakeOpenSystem openSystem = (FakeOpenSystem)map.Level.OpenSystem;
    RegionArrangementDto arrangement = new RegionArrangementDto(X: 900, Y: 700);
    openSystem.AddRegion(ItemId.Parse("domain"), "Domain", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), arrangement);
    if (isReadOnly)
    {
      openSystem.LockBy(EditLockHolder.CliSession, DateTimeOffset.UnixEpoch);
    }

    map.IsShowingRegions = isShowingRegions;
    List<MapViewRequest> requests = new List<MapViewRequest>();
    map.Level.ViewRequested += (sender, request) => requests.Add(request);
    dialogs.AnswerConfirm(true);

    // When
    await viewModel.Primary.ResetLayoutCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { DialogText.ResetLayoutQuestion }, dialogs.ConfirmQuestionsAsked);
    Assert.Equal(new[] { MapViewRequest.ResetLayout }, requests);
    Assert.DoesNotContain(nameof(IOpenSystem.ResetRegions), openSystem.Calls);
    Assert.Equal(arrangement, Assert.Single(openSystem.Current.Regions[0].Levels).Arrangement);
  }

  [Fact]
  public async Task ResetLayout_AsksFirst_AndCancelLeavesTheLayout()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    List<MapViewRequest> requests = new List<MapViewRequest>();
    viewModel.Primary.Map!.Level.ViewRequested += (sender, request) => requests.Add(request);
    dialogs.AnswerConfirm(false);

    // When
    await viewModel.Primary.ResetLayoutCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { DialogText.ResetLayoutQuestion }, dialogs.ConfirmQuestionsAsked);
    Assert.Empty(requests);
  }

  [Fact]
  public async Task GroupByFolder_SwitchesWindowGrouping_WithoutUnsavedWork()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs, sessions);
    bool canGroupBeforeOpen = viewModel.Primary.GroupByFolderCommand.CanExecute(null);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = sessions.Created[0];
    bool hadUnsavedWork = openSystem.HasUnsavedChanges;

    // When
    viewModel.Primary.GroupByFolderCommand.Execute(null);
    bool isCheckedAfterFirst = viewModel.Primary.IsGroupedByFolder;
    CodeGrouping afterFirst = viewModel.Primary.Map!.Grouping;
    viewModel.Primary.GroupByFolderCommand.Execute(null);

    // Then
    Assert.False(canGroupBeforeOpen);
    Assert.True(isCheckedAfterFirst);
    Assert.Equal(CodeGrouping.Folder, afterFirst);
    Assert.False(viewModel.Primary.IsGroupedByFolder);
    Assert.Equal(hadUnsavedWork, openSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task GroupByFolder_WhileReadOnly_IsEnabled()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs, sessions);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);

    // When
    sessions.Created[0].LockBy(EditLockHolder.Desktop, DateTimeOffset.Now);

    // Then
    Assert.True(viewModel.Primary.GroupByFolderCommand.CanExecute(null));
  }

  [Fact]
  public async Task ToggleRegions_WorksWhileReadOnlyAndIsNeverUnsavedWork()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs, sessions);
    bool canToggleBeforeOpen = viewModel.Primary.ToggleRegionsCommand.CanExecute(null);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    bool isShownAtFirst = viewModel.Primary.IsShowingRegions;
    IOpenSystem openSystem = viewModel.Primary.Map!.OpenSystem;
    sessions.Created[0].LockBy(EditLockHolder.Desktop, DateTimeOffset.Now);
    bool hadUnsavedWork = openSystem.HasUnsavedChanges;
    bool canToggleWhileReadOnly = viewModel.Primary.ToggleRegionsCommand.CanExecute(null);

    // When
    viewModel.Primary.ToggleRegionsCommand.Execute(null);

    // Then
    Assert.False(canToggleBeforeOpen);
    Assert.True(isShownAtFirst);
    Assert.True(canToggleWhileReadOnly);
    Assert.False(viewModel.Primary.IsShowingRegions);
    Assert.False(viewModel.Primary.Map!.IsShowingRegions);
    Assert.Equal(hadUnsavedWork, openSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task ShowPlatformLibraries_TogglesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    bool canShowBeforeOpen = viewModel.Primary.ShowPlatformLibrariesCommand.CanExecute(null);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);

    // When
    viewModel.Primary.ShowPlatformLibrariesCommand.Execute(null);
    bool isShownAfterFirst = viewModel.Primary.IsShowingPlatformLibraries;
    viewModel.Primary.ShowPlatformLibrariesCommand.Execute(null);

    // Then
    Assert.False(canShowBeforeOpen);
    Assert.True(isShownAfterFirst);
    Assert.False(viewModel.Primary.IsShowingPlatformLibraries);
    Assert.False(viewModel.Primary.Map!.ShowsPlatformLibraries);
  }

  [Fact]
  public async Task Find_SearchesFromTheActiveTabsLevelWithTheWindowsGrouping()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    SystemMapViewModel map = viewModel.Primary.Map!;
    FakeOpenSystem openSystem = (FakeOpenSystem)map.OpenSystem;
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    viewModel.Primary.GroupByFolderCommand.Execute(null);
    MapPlace ordersPlace = MapPlace.ForComponent(ordersId);
    map.Navigator.Open(ordersPlace, OpenWay.NewTabInFront);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ((FindDialogViewModel)dialogViewModel).SearchText = "ord";
      return false;
    });

    // When
    await viewModel.Primary.FindCommand.ExecuteAsync(null);

    // Then
    FindRequest request = openSystem.FindRequests[^1];
    CodeScopeRef ordersScope = CodeScopeRef.ForComponent(ordersId);
    Assert.Equal(ordersScope, request.Scope);
    Assert.Equal(CodeGrouping.Folder, request.Grouping);
  }

  [Fact]
  public async Task Find_PickingAnItem_JumpsToItFromTheLevelShown()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    bool canFindBeforeOpen = viewModel.Primary.FindCommand.CanExecute(null);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Primary.Map!.OpenSystem;
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.ScriptFind(new FoundItemDto("Orders", "«component»", Array.Empty<string>(), FoundPlace.CurrentLevel, null, ordersId, null));
    dialogs.AnswerDialog(dialogViewModel =>
    {
      FindDialogViewModel find = (FindDialogViewModel)dialogViewModel;
      find.SearchText = "ord";
      find.Pick(find.Results[0]);
      return true;
    });

    // When
    await viewModel.Primary.FindCommand.ExecuteAsync(null);

    // Then
    Assert.False(canFindBeforeOpen);
    Assert.Null(openSystem.FindRequests[^1].Scope);
    Assert.Equal("orders", viewModel.Primary.Map.Level.Selection.SingleBox?.Key);
  }

  [Fact]
  public async Task Layout_IsTopToBottomAtFirst_AndLeftToRightSwitchesItOnceConfirmed()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    bool canSwitchBeforeOpen = viewModel.Primary.LayOutLeftToRightCommand.CanExecute(null);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    bool isTopToBottomAtFirst = viewModel.Primary.IsLayingOutTopToBottom && !viewModel.Primary.IsLayingOutLeftToRight;
    dialogs.AnswerConfirm(true);

    // When
    await viewModel.Primary.LayOutLeftToRightCommand.ExecuteAsync(null);

    // Then
    Assert.False(canSwitchBeforeOpen);
    Assert.True(isTopToBottomAtFirst);
    Assert.Equal(new[] { DialogText.ChangeLayoutQuestion }, dialogs.ConfirmQuestionsAsked);
    Assert.True(viewModel.Primary.IsLayingOutLeftToRight);
    Assert.False(viewModel.Primary.IsLayingOutTopToBottom);
    Assert.Equal(LayoutOrientation.LeftToRight, viewModel.Primary.Map!.LayoutOrientation);
  }

  [Fact]
  public async Task Layout_SwitchNotConfirmed_KeepsTheLayoutAndItsCheck()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    dialogs.AnswerConfirm(false);
    List<string?> changed = new List<string?>();
    viewModel.Primary.PropertyChanged += (sender, args) => changed.Add(args.PropertyName);

    // When
    await viewModel.Primary.LayOutLeftToRightCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(LayoutOrientation.TopToBottom, viewModel.Primary.Map!.LayoutOrientation);
    Assert.True(viewModel.Primary.IsLayingOutTopToBottom);
    Assert.Contains(nameof(MainWindowViewModel.IsLayingOutLeftToRight), changed);
  }

  [Fact]
  public async Task Layout_PickingTheOneAlreadyUsed_AsksNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);

    // When
    await viewModel.Primary.LayOutTopToBottomCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Equal(LayoutOrientation.TopToBottom, viewModel.Primary.Map!.LayoutOrientation);
  }

  [Fact]
  public async Task ShowOtherBuildUnits_TogglesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    bool canToggleBeforeOpen = viewModel.Primary.ShowOtherBuildUnitsCommand.CanExecute(null);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    bool isShownAtFirst = viewModel.Primary.IsShowingOtherBuildUnits;

    // When
    viewModel.Primary.ShowOtherBuildUnitsCommand.Execute(null);

    // Then
    Assert.False(canToggleBeforeOpen);
    Assert.True(isShownAtFirst);
    Assert.False(viewModel.Primary.IsShowingOtherBuildUnits);
    Assert.False(viewModel.Primary.Map!.ShowsOtherBuildUnits);
  }

  [Fact]
  public async Task ShowExternalPackages_TogglesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    AppSessionViewModel viewModel = AppSessionViewModelTests.NewViewModel(dialogs);
    bool canToggleBeforeOpen = viewModel.Primary.ShowExternalPackagesCommand.CanExecute(null);
    await AppSessionViewModelTests.CreateSystem(viewModel, dialogs);
    bool isShownAtFirst = viewModel.Primary.IsShowingExternalPackages;

    // When
    viewModel.Primary.ShowExternalPackagesCommand.Execute(null);

    // Then
    Assert.False(canToggleBeforeOpen);
    Assert.True(isShownAtFirst);
    Assert.False(viewModel.Primary.IsShowingExternalPackages);
    Assert.False(viewModel.Primary.Map!.ShowsExternalPackages);
  }
}
