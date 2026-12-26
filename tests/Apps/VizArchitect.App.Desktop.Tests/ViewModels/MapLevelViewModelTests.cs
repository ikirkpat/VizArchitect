using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapLevelViewModelTests
{
  private const string FolderPath = "/systems/shop";
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId UiId = ItemId.Parse("ui");

  [Fact]
  public void BoxMenu_ChangedBoxUnderAPlan_HasRevertChange()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(level.Boxes.Single(box => box.Key == OrdersId.Value));

    // Then
    MapMenuItemViewModel revert = Assert.Single(level.BoxMenuItems, item => item.Header == MapText.RevertChange);
    revert.Command.Execute(null);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { PlanItemRef.ForComponent(OrdersId) }, write.Arguments);
  }

  [Fact]
  public void RestoreView_AsksTheMapToRestoreThatSpot()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    List<MapViewRequest> requests = new List<MapViewRequest>();
    level.ViewRequested += (sender, request) => requests.Add(request);
    MapViewSpot spot = new MapViewSpot(0.5, 10, 20);

    // When
    level.RestoreView(spot);

    // Then
    Assert.Equal(new[] { MapViewRequest.RestoreView }, requests);
    Assert.Equal(spot, level.PendingView);
  }

  [Fact]
  public void NoteView_KeepsTheLatestView()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.NoteView(new MapViewSpot(1, 0, 0));

    // When
    level.NoteView(new MapViewSpot(2, 5, 6));

    // Then
    Assert.Equal(new MapViewSpot(2, 5, 6), level.View);
  }

  [Fact]
  public void Select_Key_SelectsThatBoxWithoutCentering()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    List<MapViewRequest> requests = new List<MapViewRequest>();
    level.ViewRequested += (sender, request) => requests.Add(request);

    // When
    level.Select(OrdersId.Value);

    // Then
    Assert.Equal(OrdersId.Value, level.Selection.SingleBox?.Key);
    Assert.Empty(requests);
  }

  [Fact]
  public void BoxMenu_UnchangedBox_HasNoRevertChange()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(level.Boxes.Single(box => box.Key == BillingId.Value));

    // Then
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.RevertChange);
  }

  [Fact]
  public void Close_ThenChanged_DoesNotReload()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.Close();

    // When
    openSystem.AddComponent(ItemId.Parse("payments"), "Payments", null);

    // Then
    Assert.Equal(2, level.Boxes.Count);
  }

  [Fact]
  public void RemoveAndOpen_WhileBusy_CannotExecute()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, activity);
    level.Selection.Replace(level.Boxes.Single(box => box.Key == BillingId.Value));
    bool couldRemoveBefore = level.RemoveSelectedCommand.CanExecute(null);

    // When
    _ = activity.RunInBackground(() => 0);

    // Then
    Assert.True(couldRemoveBefore);
    Assert.False(level.RemoveSelectedCommand.CanExecute(null));
    Assert.False(level.OpenSelectedComponentCommand.CanExecute(null));
  }

  [Fact]
  public void IsBusy_FollowsTheActivity()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, activity);
    List<string?> changed = new List<string?>();
    level.PropertyChanged += (sender, args) => changed.Add(args.PropertyName);

    // When
    _ = activity.RunInBackground(() => 0);
    bool isBusyWhileRunning = level.IsBusy;
    runner.FinishWork();

    // Then
    Assert.True(isBusyWhileRunning);
    Assert.False(level.IsBusy);
    Assert.Equal(2, changed.Count(name => name == nameof(MapLevelViewModel.IsBusy)));
  }

  [Fact]
  public void Selection_ReplacesSelectedBoxAndLine_MenusFollowIt()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    List<string?> changed = new List<string?>();
    level.PropertyChanged += (sender, args) => changed.Add(args.PropertyName);
    MapBoxViewModel orders = level.Boxes.Single(box => box.Key == OrdersId.Value);

    // When
    level.Selection.Replace(orders);

    // Then
    Assert.Same(orders, level.Selection.SingleBox);
    Assert.Contains(nameof(MapLevelViewModel.BoxMenuItems), changed);
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.RevertChange);
  }

  [Fact]
  public void Reload_KeepsSelectedKeysEvenWhenTheirBoxesAreHidden()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes.Single(box => box.Key == OrdersId.Value));
    level.HideCommand.Execute(null);

    // When
    openSystem.AddComponent(ItemId.Parse("payments"), "Payments", null);
    bool isSelectedWhileHidden = level.Selection.Contains(OrdersId.Value);
    level.Show(level.HiddenBoxes.ToList());

    // Then
    Assert.True(isSelectedWhileHidden);
    Assert.Equal(OrdersId.Value, level.Selection.SingleBox?.Key);
  }

  [Fact]
  public void RightClickOnUnselectedBox_ReplacesTheSelection()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    MapBoxViewModel orders = level.Boxes.Single(box => box.Key == OrdersId.Value);
    MapBoxViewModel billing = level.Boxes.Single(box => box.Key == BillingId.Value);
    level.Selection.Replace(orders);

    // When
    level.SelectForMenu(billing);

    // Then
    Assert.Same(billing, level.Selection.SingleBox);
  }

  [Fact]
  public void BoxMenuItems_WithSeveralSelected_GivesSelectionMenuItems()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(new[] { OrdersId.Value, BillingId.Value }, Array.Empty<MapLineViewModel>());

    // Then
    Assert.Equal(level.SelectionMenuItems.Select(item => item.Header).Concat(new[] { MapText.MoveToRegion, MapText.Comment }), level.BoxMenuItems.Select(item => item.Header));
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.RemoveSelected);
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.RevertChange);
  }

  [Fact]
  public async Task RemoveSelected_WithSeveral_CallsRemoveItemsWithoutAsking()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(new[] { OrdersId.Value, BillingId.Value }, Array.Empty<MapLineViewModel>());

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    IReadOnlyList<PlanItemRef> removed = Assert.Single(openSystem.RemovedItemLists);
    Assert.Equal(new[] { PlanItemRef.ForComponent(OrdersId), PlanItemRef.ForComponent(BillingId) }, removed.OrderBy(item => item.Id!.Value, StringComparer.Ordinal).Reverse());
  }

  [Fact]
  public async Task RemoveSelected_WithSeveral_RemovesThemInTheBackground()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(runner));
    runner.FinishWork();
    level.Selection.Replace(new[] { OrdersId.Value, BillingId.Value }, Array.Empty<MapLineViewModel>());

    // When
    Task remove = level.RemoveSelectedCommand.ExecuteAsync(null);
    bool isRemovedOnTheUiThread = openSystem.RemovedItemLists.Count > 0;
    runner.FinishWork();
    await remove;

    // Then
    Assert.False(isRemovedOnTheUiThread);
    Assert.Single(openSystem.RemovedItemLists);
  }

  [Fact]
  public async Task RemoveSelected_WithOne_StillAsks()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes.Single(box => box.Key == BillingId.Value));

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(openSystem.RemovedItemLists);
    Assert.Equal(2, openSystem.Current.Components.Count);
  }

  [Fact]
  public void ReplaceBoxes_WhileDiffsOnly_HidesBoxesMarkedOutsideAndTheirLines()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingOutsideTheDiffs();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.IsDiffsOnly = true;

    // Then
    Assert.Equal(new[] { OrdersId.Value }, level.Boxes.Select(box => box.Key));
    Assert.Empty(level.Lines);
  }

  [Fact]
  public void TurningDiffsOnlyOff_KeepsBoxesHiddenByHand()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingOutsideTheDiffs();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes.Single(box => box.Key == OrdersId.Value));
    level.HideCommand.Execute(null);
    level.IsDiffsOnly = true;

    // When
    level.IsDiffsOnly = false;

    // Then
    Assert.Equal(new[] { BillingId.Value }, level.Boxes.Select(box => box.Key));
  }

  [Fact]
  public void HideWhileDiffsOnly_StaysHiddenAfterTurningItOff()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingOutsideTheDiffs();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsDiffsOnly = true;
    level.Selection.Replace(level.Boxes.Single(box => box.Key == OrdersId.Value));
    level.HideCommand.Execute(null);

    // When
    level.IsDiffsOnly = false;

    // Then
    Assert.Equal(new[] { BillingId.Value }, level.Boxes.Select(box => box.Key));
  }

  [Fact]
  public void ShownEmptyHint_EveryBoxHiddenByDiffsOnly_SaysNothingChangesHere()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingOutsideTheDiffs();
    openSystem.OutsideDiffs.Add(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId)));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.IsDiffsOnly = true;

    // Then
    Assert.True(level.IsEmpty);
    Assert.Equal(MapText.DiffsOnlyEmptyHint, level.ShownEmptyHint);
  }

  [Fact]
  public void ShownEmptyHint_WhenShowRemovedHidesEveryBoxWithoutShowOnlyDiffs_IsTheLevelsOwnHint()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithEveryComponentRemoved();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.IsShowingRemoved = false;

    // Then
    Assert.True(level.IsEmpty);
    Assert.Equal(level.EmptyHint, level.ShownEmptyHint);
  }

  [Fact]
  public void ShownEmptyHint_WhileDiffsOnlyAndEveryBoxHiddenByDiffsOrShowRemoved_IsTheDiffsOnlyHint()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithEveryComponentRemoved();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsDiffsOnly = true;

    // When
    level.IsShowingRemoved = false;

    // Then
    Assert.True(level.IsEmpty);
    Assert.Equal(MapText.DiffsOnlyEmptyHint, level.ShownEmptyHint);
  }

  [Fact]
  public void ShownEmptyHint_LevelWithNoBoxes_IsTheLevelsOwnHint()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();

    // When
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.True(level.IsEmpty);
    Assert.Equal(level.EmptyHint, level.ShownEmptyHint);
  }

  [Fact]
  public void HiddenBoxes_WhileDiffsOnly_ListsHiddenByHandAndByDiffsOnly()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingOutsideTheDiffs();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes.Single(box => box.Key == OrdersId.Value));
    level.HideCommand.Execute(null);

    // When
    level.IsDiffsOnly = true;

    // Then
    Assert.Equal(new[] { OrdersId.Value, BillingId.Value }, level.HiddenBoxes.Select(box => box.Key));
    Assert.True(level.ShowHiddenCommand.CanExecute(null));
  }

  [Fact]
  public void ShowAllHidden_WhileDiffsOnly_ShowsEverythingAndTurnsDiffsOnlyOff()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingOutsideTheDiffs();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsDiffsOnly = true;
    level.Selection.Replace(level.Boxes.Single(box => box.Key == OrdersId.Value));
    level.HideCommand.Execute(null);

    // When
    level.ShowAllHiddenCommand.Execute(null);

    // Then
    Assert.False(level.IsDiffsOnly);
    Assert.Equal(new[] { BillingId.Value, OrdersId.Value }, level.Boxes.Select(box => box.Key).Order());
    Assert.Empty(level.HiddenBoxes);
  }

  [Fact]
  public void HiddenBoxes_WhileShowRemovedOff_ListsTheRemovedBox()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingRemoved();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.IsShowingRemoved = false;

    // Then
    HiddenBoxViewModel billing = Assert.Single(level.HiddenBoxes);
    Assert.Equal(BillingId.Value, billing.Key);
  }

  [Fact]
  public void Show_RemovedBoxPickedFromShowHidden_StaysShownWhileShowRemovedOffWithItsLines()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingRemoved();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsShowingRemoved = false;

    // When
    level.Show(level.HiddenBoxes.ToList());

    // Then
    Assert.Equal(new[] { BillingId.Value, OrdersId.Value }, level.Boxes.Select(box => box.Key).Order());
    MapLineViewModel line = Assert.Single(level.Lines);
    Assert.True(line.IsWhollyRemoved);
  }

  [Fact]
  public void ShowConnectedNodes_WhileShowRemovedOff_BringsBackTheRemovedNeighborAndItsWhollyRemovedLine()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingRemoved();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsShowingRemoved = false;
    level.Selection.Replace(level.Boxes.Single(box => box.Key == OrdersId.Value));

    // When
    level.ShowConnectedNodesCommand.Execute(null);

    // Then
    Assert.Contains(level.Boxes, box => box.Key == BillingId.Value);
    Assert.Single(level.Lines);
  }

  [Fact]
  public void Show_BoxHiddenByShowOnlyDiffsAndShowRemoved_ComesBack()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingRemoved();
    openSystem.OutsideDiffsLessRemoved.Add(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(BillingId)));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsDiffsOnly = true;
    level.IsShowingRemoved = false;

    // When
    level.Show(level.HiddenBoxes.ToList());

    // Then
    Assert.Contains(level.Boxes, box => box.Key == BillingId.Value);
  }

  [Fact]
  public void IsShowingRemoved_TurnedOn_ForgetsRemovedBoxesBroughtBack()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingRemoved();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsShowingRemoved = false;
    level.Show(level.HiddenBoxes.ToList());
    bool wasBroughtBack = level.Boxes.Any(box => box.Key == BillingId.Value);

    // When
    level.IsShowingRemoved = true;
    level.IsShowingRemoved = false;

    // Then
    Assert.True(wasBroughtBack);
    Assert.DoesNotContain(level.Boxes, box => box.Key == BillingId.Value);
  }

  [Fact]
  public void IsDiffsOnly_TurnedOff_KeepsRemovedBoxesBroughtBack()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithBillingRemoved();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsDiffsOnly = true;
    level.IsShowingRemoved = false;
    level.Show(level.HiddenBoxes.ToList());

    // When
    level.IsDiffsOnly = false;

    // Then
    Assert.Contains(level.Boxes, box => box.Key == BillingId.Value);
  }

  [Fact]
  public void ShowConnectedNodes_BringsBackNeighboursHiddenByHideWithNoPlan()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(planIsOpen: false, ("orders", "billing"));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "billing"));
    level.HideCommand.Execute(null);
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "orders"));

    // When
    level.ShowConnectedNodesCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "billing", "orders" }, level.Boxes.Select(box => box.Key).Order());
    Assert.Empty(level.HiddenBoxes);
    Assert.Single(level.Lines);
  }

  [Fact]
  public void ShowConnectedNodes_WhileDiffsOnly_BringsBackNeighboursEitherDirectionOneStepOut()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(planIsOpen: true, ("billing", "orders"), ("orders", "shipping"), ("shipping", "payments"));
    MarkOutsideTheDiffs(openSystem, "billing", "shipping", "payments");
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsDiffsOnly = true;
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "orders"));

    // When
    level.ShowConnectedNodesCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "billing", "orders", "shipping" }, level.Boxes.Select(box => box.Key).Order());
    Assert.Equal(new[] { "payments" }, level.HiddenBoxes.Select(box => box.Key));
    Assert.True(level.IsDiffsOnly);
  }

  [Fact]
  public void ShowConnectedNodes_WhilePrimarilyNodes_BringsBackTheUnchangedTarget()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(planIsOpen: true, ("orders", "billing"));
    openSystem.OutsidePrimaryDiffs.Add(ComponentBox("billing"));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsDiffsOnly = true;
    level.IsPrimarilyNodes = true;
    List<string> keysBefore = level.Boxes.Select(box => box.Key).ToList();
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "orders"));

    // When
    level.ShowConnectedNodesCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "orders" }, keysBefore);
    Assert.Equal(new[] { "billing", "orders" }, level.Boxes.Select(box => box.Key).Order());
    Assert.Single(level.Lines);
  }

  [Fact]
  public void HiddenBoxes_WhilePrimarilyNodes_ListsTheUnchangedTarget()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(planIsOpen: true, ("orders", "billing"));
    openSystem.OutsidePrimaryDiffs.Add(ComponentBox("billing"));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsDiffsOnly = true;

    // When
    level.IsPrimarilyNodes = true;

    // Then
    Assert.Equal(new[] { "billing" }, level.HiddenBoxes.Select(box => box.Key));
  }

  [Fact]
  public void ShowConnectedNodes_WhileConnectionsHidden_ShowsOnlyTheLinesToTheBroughtBackBoxes()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(planIsOpen: true, ("billing", "orders"), ("orders", "shipping"), ("billing", "shipping"));
    MarkOutsideTheDiffs(openSystem, "billing", "shipping");
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.IsDiffsOnly = true;
    level.HideAllConnectionsCommand.Execute(null);
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "orders"));

    // When
    level.ShowConnectedNodesCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "billing", "orders", "shipping" }, level.Boxes.Select(box => box.Key).Order());
    List<(string, string)> lines = level.Lines.Select(line => (line.SourceKey, line.TargetKey)).Order().ToList();
    Assert.Equal(new[] { ("billing", "orders"), ("orders", "shipping") }, lines);
  }

  [Fact]
  public void BoxMenu_NoHiddenNeighbour_HasNoShowConnectedNodes()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(planIsOpen: false, ("orders", "billing"));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "orders"));

    // Then
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.ShowConnectedNodes);
  }

  [Fact]
  public void BoxMenu_HiddenNeighbour_HasShowConnectedNodesAfterHide()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(planIsOpen: false, ("orders", "billing"));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "billing"));
    level.HideCommand.Execute(null);

    // When
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "orders"));

    // Then
    List<string> headers = level.BoxMenuItems.Select(item => item.Header).ToList();
    int hideAt = headers.IndexOf(MapText.Hide);
    Assert.Equal(MapText.ShowConnectedNodes, headers[hideAt + 1]);
  }

  // A shop whose components are named by the lines' ends, with those lines on its System level as
  // Core gives it; with a plan open or not.
  [Fact]
  public async Task CommentOnSelection_StartsOneThreadOnEverySelectedBoxAndLine()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(true, ("orders", "billing"));
    openSystem.IntegrationPatterns = openSystem.IntegrationPatterns.Append(new IntegrationPatternDto(ItemId.Parse("references"), "references code in")).ToList();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerComment("Why?");
    SystemLevelViewModel level = CommentMenuTests.LevelOn(openSystem, dialogs);
    level.Selection.Replace(new[] { "orders", "billing" }, level.Lines);

    // When
    await ((IAsyncRelayCommand)CommentMenuTests.CommentItem(level.BoxMenuItems).Command).ExecuteAsync(null);

    // Then
    PlanItemRef orders = PlanItemRef.ForComponent(OrdersId);
    PlanItemRef billing = PlanItemRef.ForComponent(BillingId);
    NoteTargetRef[] targets =
    {
      NoteTargetRef.ForItem(orders),
      NoteTargetRef.ForItem(billing),
      NoteTargetRef.ForLine(new NoteLineRef(orders, billing, ItemId.Parse("references"))),
    };
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(new object?[] { ThreadPlaceDto.OnItems(targets), "Why?" }, write.Arguments);
  }

  [Fact]
  public async Task CommentOnEmptySpace_StartsAnInsideThreadOnTheScope()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(true, ("orders", "billing"));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerComment("About the system");
    SystemLevelViewModel level = CommentMenuTests.LevelOn(openSystem, dialogs);

    // When
    await ((IAsyncRelayCommand)CommentMenuTests.CommentItem(level.MapMenuItems).Command).ExecuteAsync(null);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(ThreadPlaceDto.InsideOf(PlanItemRef.ForSystem(openSystem.Current.Id)), write.Arguments[0]);
  }

  [Fact]
  public async Task Comment_DialogCancelled_WritesNothing()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(true, ("orders", "billing"));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerComment(null);
    SystemLevelViewModel level = CommentMenuTests.LevelOn(openSystem, dialogs);
    level.Selection.Replace(CommentMenuTests.BoxOf(level, "orders"));

    // When
    await ((IAsyncRelayCommand)CommentMenuTests.CommentItem(level.BoxMenuItems).Command).ExecuteAsync(null);

    // Then
    Assert.Empty(openSystem.NoteWrites);
  }

  [Fact]
  public async Task Comment_StartFails_ShowsTheError()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(true, ("orders", "billing"));
    openSystem.FailNextWith("The plan file is being written by another app; try again.");
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerComment("Why?");
    SystemLevelViewModel level = CommentMenuTests.LevelOn(openSystem, dialogs);
    level.Selection.Replace(CommentMenuTests.BoxOf(level, "orders"));

    // When
    await ((IAsyncRelayCommand)CommentMenuTests.CommentItem(level.BoxMenuItems).Command).ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { "The plan file is being written by another app; try again." }, dialogs.ErrorsShown);
  }

  [Fact]
  public void Reveal_AHiddenTargetBox_ShowsItAgain()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(true, ("orders", "billing"));
    NoteTargetRef onOrders = NoteTargetRef.ForItem(PlanItemRef.ForComponent(OrdersId));
    openSystem.RaiseNotesChanged(CommentThreadsViewModelTests.ThreadOn("t-1", onOrders));
    SystemLevelViewModel level = CommentMenuTests.LevelOn(openSystem);
    level.Selection.Replace(CommentMenuTests.BoxOf(level, "orders"));
    level.HideCommand.Execute(null);

    // When
    level.Reveal(Listed(openSystem.HeldThreads[0]));

    // Then
    Assert.Empty(level.HiddenBoxes);
    Assert.Equal(new[] { "t-1" }, level.Comments.OpenThreadIds);
  }

  [Fact]
  public void Reveal_SelectsTheDrawnTargetBoxesAndLinesAndAsksToCenter()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(true, ("orders", "billing"));
    openSystem.IntegrationPatterns = openSystem.IntegrationPatterns.Append(new IntegrationPatternDto(ItemId.Parse("references"), "references code in")).ToList();
    PlanItemRef orders = PlanItemRef.ForComponent(OrdersId);
    PlanItemRef billing = PlanItemRef.ForComponent(BillingId);
    NoteTargetRef line = NoteTargetRef.ForLine(new NoteLineRef(orders, billing, ItemId.Parse("references")));
    openSystem.RaiseNotesChanged(CommentThreadsViewModelTests.ThreadOn("t-1", NoteTargetRef.ForItem(orders), line));
    SystemLevelViewModel level = CommentMenuTests.LevelOn(openSystem);
    List<MapViewRequest> requests = new List<MapViewRequest>();
    level.ViewRequested += (sender, request) => requests.Add(request);

    // When
    level.Reveal(Listed(openSystem.HeldThreads[0]));

    // Then
    Assert.True(level.Selection.Contains("orders"));
    Assert.Single(level.Selection.Lines);
    Assert.Equal(new[] { MapViewRequest.CenterOnSelectedBox }, requests);
  }

  [Fact]
  public void Reveal_AnInsideThread_LeavesTheSelectionAlone()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(true, ("orders", "billing"));
    ThreadPlaceDto insideShop = ThreadPlaceDto.InsideOf(PlanItemRef.ForSystem(openSystem.Current.Id));
    openSystem.RaiseNotesChanged(new ThreadDto("t-1", insideShop, CommentThreadsViewModelTests.Note("n-1"), Array.Empty<NoteDto>()));
    SystemLevelViewModel level = CommentMenuTests.LevelOn(openSystem);
    level.Selection.Replace(CommentMenuTests.BoxOf(level, "billing"));

    // When
    level.Reveal(Listed(openSystem.HeldThreads[0]));

    // Then
    Assert.True(level.Selection.Contains("billing"));
    Assert.Equal(new[] { "t-1" }, level.Comments.OpenThreadIds);
  }

  [Fact]
  public void Reload_ReadsThreadsOnInTheBackground()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithLines(true, ("orders", "billing"));
    openSystem.RaiseNotesChanged(CommentThreadsViewModelTests.ThreadOn("t-1", NoteTargetRef.ForItem(PlanItemRef.ForComponent(OrdersId))));
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(runner));
    bool isReadYet = level.Comments.Threads.Count > 0;

    // When
    runner.FinishWork();

    // Then
    Assert.False(isReadYet);
    Assert.False(level.IsBusy);
    Assert.Single(level.Comments.Threads);
  }

  private static ListedThreadDto Listed(ThreadDto thread)
  {
    return new ListedThreadDto(thread, Array.Empty<NamedTargetDto>(), null, new ThreadViewRef(null));
  }

  internal static FakeOpenSystem ShopWithLines(bool planIsOpen, params (string From, string To)[] lines)
  {
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, FolderPath, false);
    List<string> ids = lines.SelectMany(line => new[] { line.From, line.To }).Distinct().ToList();
    foreach (string id in ids)
    {
      openSystem.AddComponent(ItemId.Parse(id), id, null);
    }

    List<CodeBoxDto> boxes = ids
      .Select(id => new CodeBoxDto(ComponentBox(id), id, "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false))
      .ToList();
    List<CodeLineDto> codeLines = lines
      .Select(line => new CodeLineDto(ComponentBox(line.From), ComponentBox(line.To), "references code in", 1, null, IsRollUp: true))
      .ToList();
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), new CodeMapDto(boxes, codeLines, Array.Empty<CodeCrumbDto>()));
    if (planIsOpen)
    {
      openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
      openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    }

    return openSystem;
  }

  private static void MarkOutsideTheDiffs(FakeOpenSystem openSystem, params string[] componentIds)
  {
    foreach (string componentId in componentIds)
    {
      openSystem.OutsideDiffs.Add(ComponentBox(componentId));
    }
  }

  private static CodeBoxRef ComponentBox(string componentId) => CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse(componentId)));

  // The shop under a plan that renames Orders, whose System level Core gives with Orders →
  // Billing and Billing marked outside the plan's diffs.
  internal static FakeOpenSystem ShopWithBillingOutsideTheDiffs()
  {
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId));
    CodeBoxRef billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(BillingId));
    CodeBoxDto ordersBox = new CodeBoxDto(orders, "Orders", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto billingBox = new CodeBoxDto(billing, "Billing", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeLineDto line = new CodeLineDto(orders, billing, "references code in", 1, null, IsRollUp: true);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), new CodeMapDto(new[] { ordersBox, billingBox }, new[] { line }, Array.Empty<CodeCrumbDto>()));
    openSystem.OutsideDiffs.Add(billing);
    return openSystem;
  }

  // The shop under a plan that renames Orders and removes Billing, whose System level Core gives
  // with a wholly removed line Orders → Billing.
  internal static FakeOpenSystem ShopWithBillingRemoved()
  {
    PlanStatusDto renamed = new PlanStatusDto(new[] { PlanStatus.Renamed }, null);
    PlanStatusDto removed = new PlanStatusDto(new[] { PlanStatus.Removed }, null);
    ComponentDto orders = new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>(), renamed);
    ComponentDto billing = new ComponentDto(BillingId, "Billing", null, Array.Empty<BuildUnitDto>(), removed);
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = new[] { orders, billing } };
    FakeOpenSystem openSystem = new FakeOpenSystem(shop, FolderPath, false);
    CodeBoxRef ordersRef = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId));
    CodeBoxRef billingRef = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(BillingId));
    CodeBoxDto ordersBox = new CodeBoxDto(ordersRef, "Orders", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto billingBox = new CodeBoxDto(billingRef, "Billing", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeLineDto line = new CodeLineDto(ordersRef, billingRef, "references code in", 1, null, IsRollUp: true, PlanStatus: removed);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), new CodeMapDto(new[] { ordersBox, billingBox }, new[] { line }, Array.Empty<CodeCrumbDto>()));
    openSystem.WhollyRemovedLines.Add((ordersRef, billingRef));
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    return openSystem;
  }

  // The shop under a plan that removes both Orders and Billing.
  internal static FakeOpenSystem ShopWithEveryComponentRemoved()
  {
    PlanStatusDto removed = new PlanStatusDto(new[] { PlanStatus.Removed }, null);
    ComponentDto orders = new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>(), removed);
    ComponentDto billing = new ComponentDto(BillingId, "Billing", null, Array.Empty<BuildUnitDto>(), removed);
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = new[] { orders, billing } };
    FakeOpenSystem openSystem = new FakeOpenSystem(shop, FolderPath, false);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    return openSystem;
  }

  internal static FakeOpenSystem ShopWithAPlanOpen()
  {
    PlanStatusDto renamed = new PlanStatusDto(new[] { PlanStatus.Renamed }, null);
    PlanStatusDto unchanged = new PlanStatusDto(new[] { PlanStatus.Unchanged }, null);
    ComponentDto orders = new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>(), renamed);
    ComponentDto billing = new ComponentDto(BillingId, "Billing", null, Array.Empty<BuildUnitDto>(), unchanged);
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = new[] { orders, billing } };
    FakeOpenSystem openSystem = new FakeOpenSystem(shop, FolderPath, false);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    openSystem.PlanChanges = new[]
    {
      new PlanChangeDto(PlanItemRef.ForComponent(OrdersId), "Orders", "«component»", renamed, null, null, null, Array.Empty<PlanChangeDto>()),
    };
    return openSystem;
  }

  [Fact]
  public async Task LinkEndOf_ARegionBox_IsTheRegion()
  {
    // Given
    SystemLevelViewModel level = LevelWithTwoRegions(out FakeOpenSystem openSystem);
    MapBoxViewModel ui = level.Boxes.Single(box => box.RegionId == UiId);
    MapBoxViewModel orders = level.Boxes.Single(box => box.RegionId == OrdersId);
    SourcePointDto dependent = level.SourcePointsOf(ui)[0];

    // When
    level.StartLinking(ui, dependent);
    await level.FinishLinkingOn(orders);

    // Then
    Assert.Equal(openSystem.RegionSourcePoints, level.SourcePointsOf(ui));
    IntegrationRef link = Assert.Single(openSystem.Current.Integrations).Link;
    Assert.Equal(UiDependsOnOrders(), link);
  }

  [Fact]
  public async Task Linking_FromARegion_GivesNoVerdictForAComponentWithTheSameId()
  {
    // Given
    SystemLevelViewModel level = LevelWithTwoRegions(out FakeOpenSystem openSystem);
    MapBoxViewModel ui = level.Boxes.Single(box => box.RegionId == UiId);
    MapBoxViewModel ordersComponent = level.Boxes.Single(box => box.Key == OrdersId.Value);

    // When
    level.StartLinking(ui, level.SourcePointsOf(ui)[0]);
    await level.FinishLinkingOn(ordersComponent);

    // Then
    Assert.Null(level.Linking!.VerdictFor(ordersComponent));
    Assert.Empty(openSystem.Current.Integrations);
  }

  [Fact]
  public async Task FinishLinkingInEmptySpace_FromARegion_CancelsAndAddsNothing()
  {
    // Given
    SystemLevelViewModel level = LevelWithTwoRegions(out FakeOpenSystem openSystem);
    MapBoxViewModel ui = level.Boxes.Single(box => box.RegionId == UiId);
    level.StartLinking(ui, level.SourcePointsOf(ui)[0]);

    // When
    await level.FinishLinkingInEmptySpace();

    // Then
    Assert.Null(level.Linking);
    Assert.Empty(openSystem.Current.Integrations);
  }

  [Fact]
  public async Task ARegionConnection_IsRemovedByItsMenuAndByDelete()
  {
    // Given
    SystemLevelViewModel level = LevelWithTwoRegions(out FakeOpenSystem openSystem);
    openSystem.AddIntegration(UiDependsOnOrders());
    MapLineViewModel line = Assert.Single(level.Lines);

    // When
    level.Selection.Replace(line);
    IReadOnlyList<string> menu = level.LineMenuItems.Select(item => item.Header).ToList();
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { MapText.RemoveIntegration }, menu);
    Assert.Empty(openSystem.Current.Integrations);
    Assert.Empty(level.Lines);
  }

  private static IntegrationRef UiDependsOnOrders()
  {
    return new IntegrationRef(
      LinkEndRef.ForRegion(UiId),
      ItemId.Parse("dependent-region"),
      LinkEndRef.ForRegion(OrdersId),
      ItemId.Parse("needed-region"),
      ItemId.Parse("depends-on"));
  }

  // The system level with the Orders component beside two regions, one with the same ID.
  private static SystemLevelViewModel LevelWithTwoRegions(out FakeOpenSystem openSystem)
  {
    FakeOpenSystem shop = FakeOpenSystem.NewSystem();
    shop.AddComponent(OrdersId, "Orders", null);
    foreach (ItemId regionId in new[] { UiId, OrdersId })
    {
      shop.AddRegion(regionId, regionId.Value, null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    }

    shop.AnswerCodeMap(request => RegionBoxes.ConnectedMap(shop, RegionBoxes.Circle(UiId.Value), RegionBoxes.Circle(OrdersId.Value)));
    openSystem = shop;
    return new SystemLevelViewModel(shop, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
  }
}
