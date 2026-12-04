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
    Assert.Equal(level.SelectionMenuItems.Select(item => item.Header), level.BoxMenuItems.Select(item => item.Header));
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

  private static FakeOpenSystem ShopWithAPlanOpen()
  {
    PlanStatusDto renamed = new PlanStatusDto(new[] { PlanStatus.Renamed }, null);
    PlanStatusDto unchanged = new PlanStatusDto(new[] { PlanStatus.Unchanged }, null);
    ComponentDto orders = new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>(), renamed);
    ComponentDto billing = new ComponentDto(BillingId, "Billing", null, Array.Empty<BuildUnitDto>(), unchanged);
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = new[] { orders, billing } };
    FakeOpenSystem openSystem = new FakeOpenSystem(shop, FolderPath, false);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch));
    openSystem.OpenPlan(PlanId);
    openSystem.PlanChanges = new[]
    {
      new PlanChangeDto(PlanItemRef.ForComponent(OrdersId), "Orders", "«component»", renamed, null, null, null, Array.Empty<PlanChangeDto>()),
    };
    return openSystem;
  }
}
