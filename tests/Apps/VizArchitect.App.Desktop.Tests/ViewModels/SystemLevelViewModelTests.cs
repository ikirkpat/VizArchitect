using VizArchitect.App.Desktop.Text;
using System.Globalization;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class SystemLevelViewModelTests
{
  [Fact]
  public async Task AddComponent_WhenConfirmed_ShowsANewBoxAndKeepsTheSystemUnsaved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewOpenSystem();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    string name = "Orders";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      dialog.IdText = "orders";
      dialog.Name = name;
      return dialog.Confirm();
    });

    // When
    await level.AddComponentCommand.ExecuteAsync(null);

    // Then
    MapBoxViewModel box = Assert.Single(level.Boxes);
    Assert.Equal(name, box.Name);
    Assert.True(openSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task EditComponent_WhenConfirmed_UpdatesTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);
    string newName = "Orders API";
    string? idShownInDialog = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      idShownInDialog = dialog.IdText;
      dialog.Name = newName;
      return dialog.Confirm();
    });

    // When
    await level.EditComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("orders", idShownInDialog);
    Assert.Equal(newName, Assert.Single(level.Boxes).Name);
  }

  [Fact]
  public async Task RemoveComponent_RemovesTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);

    // When
    await level.RemoveComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(level.Boxes);
    Assert.Empty(openSystem.Current.Components);
  }

  [Fact]
  public async Task RemoveComponent_AsksFirstNamingItAndWhatItOwns()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    FakeOpenSystem openSystem = NewOpenSystem();
    string name = "Orders";
    openSystem.AddComponent(ItemId.Parse("orders"), name, null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);

    // When
    await level.RemoveComponentCommand.ExecuteAsync(null);

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Equal(string.Format(CultureInfo.CurrentCulture, DialogText.RemoveComponentQuestionFormat, name), question);
  }

  [Fact]
  public async Task RemoveComponent_WhenCancelled_KeepsTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);

    // When
    await level.RemoveComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Single(level.Boxes);
    Assert.Single(openSystem.Current.Components);
  }

  [Fact]
  public void EditComponent_ThatChangesTheId_GivesTheNewBoxThePreviousKey()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-api");
    openSystem.AddComponent(oldId, "Orders", null);
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));

    // When
    openSystem.EditComponent(oldId, newId, "Orders API", null);

    // Then
    MapBoxViewModel renamedBox = level.Boxes.Single(box => box.Key == newId.Value);
    MapBoxViewModel otherBox = level.Boxes.Single(box => box.Key == "billing");
    Assert.Equal(oldId.Value, renamedBox.PreviousKey);
    Assert.Null(otherBox.PreviousKey);
  }

  [Fact]
  public void EditComponent_ThatKeepsTheId_LeavesNoPreviousKey()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId id = ItemId.Parse("orders");
    openSystem.AddComponent(id, "Orders", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));

    // When
    openSystem.EditComponent(id, id, "Orders API", null);

    // Then
    Assert.Null(Assert.Single(level.Boxes).PreviousKey);
  }

  [Fact]
  public async Task RenameComponent_OpensTheRenameDialogForTheSelectedBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);
    string newName = "Orders API";
    string? idShownInDialog = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RenameComponentDialogViewModel dialog = (RenameComponentDialogViewModel)dialogViewModel;
      idShownInDialog = dialog.IdText;
      dialog.Name = newName;
      return dialog.Confirm();
    });

    // When
    await level.RenameComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("orders", idShownInDialog);
    Assert.Equal(newName, Assert.Single(level.Boxes).Name);
  }

  [Fact]
  public void RenameComponent_IsDisabledWithNothingSelected()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));

    // When
    bool canRenameWithNothingSelected = level.RenameComponentCommand.CanExecute(null);
    level.Selection.Replace(level.Boxes[0]);
    bool canRenameWithABoxSelected = level.RenameComponentCommand.CanExecute(null);

    // Then
    Assert.False(canRenameWithNothingSelected);
    Assert.True(canRenameWithABoxSelected);
  }


  [Fact]
  public void OpenBoxCommand_OpensThatComponentsLevel()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapBoxViewModel ordersBox = map.Level.Boxes[0];

    // When
    map.Level.OpenBoxCommand.Execute(new BoxOpenRequest(ordersBox, OpenWay.InPlace));

    // Then
    ComponentLevelViewModel shown = Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.Equal(ordersId, shown.ComponentId);
  }

  [Fact]
  public void OpenBox_NewTabInFront_AsksNavigatorWithPlace()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    List<ItemId> openedInPlace = new List<ItemId>();
    List<(MapPlace Place, OpenWay Way)> openedElsewhere = new List<(MapPlace Place, OpenWay Way)>();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), openedInPlace.Add, new MapActivity(new InlineBackgroundRunner()));
    level.OpenElsewhere = (place, way) => openedElsewhere.Add((place, way));

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(level.Boxes[0], OpenWay.NewTabInFront));

    // Then
    MapPlace expected = MapPlace.ForComponent(ordersId);
    (MapPlace Place, OpenWay Way) opened = Assert.Single(openedElsewhere);
    Assert.Equal((expected, OpenWay.NewTabInFront), opened);
    Assert.Empty(openedInPlace);
  }

  [Fact]
  public void BoxMenuItems_AreOpenOpenInNewTabEditRenameRemove()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    List<string> headers = map.Level.BoxMenuItems.Select(item => item.Header).ToList();

    // Then
    Assert.Equal(new[] { MapText.Open, MapText.OpenInNewTab, MapText.SplitToNewWindow, MapText.EditComponent, MapText.RenameComponent, MapText.Hide, MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom, MapText.RemoveComponent }, headers);
  }

  [Fact]
  public async Task Hide_TakesTheBoxOffAndLeavesTheSystemSaved()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    await openSystem.Save("shop");
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);

    // When
    level.HideCommand.Execute(null);

    // Then
    Assert.Equal("Billing", Assert.Single(level.Boxes).Name);
    Assert.False(openSystem.HasUnsavedChanges);
    Assert.True(level.ShowAllHiddenCommand.CanExecute(null));
  }

  [Fact]
  public void ViewStateCopy_ThenApply_KeepsHiddenBoxes()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddComponent(billingId, "Billing", null);
    SystemLevelViewModel source = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    MapBoxViewModel ordersBox = source.Boxes.Single(box => box.Key == ordersId.Value);
    source.Selection.Replace(ordersBox);
    source.HideCommand.Execute(null);
    SystemLevelViewModel copy = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    LevelViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    MapBoxViewModel left = Assert.Single(copy.Boxes);
    Assert.Equal("Billing", left.Name);
    source.ShowAllHiddenCommand.Execute(null);
    Assert.Single(copy.Boxes);
  }

  [Fact]
  public void Hide_StaysHiddenWhenTheSystemChanges()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);
    level.HideCommand.Execute(null);

    // When
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);

    // Then
    Assert.Equal("Billing", Assert.Single(level.Boxes).Name);
  }

  [Fact]
  public void ShowAllHidden_BringsEveryHiddenBoxBack()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);
    level.HideCommand.Execute(null);
    level.Selection.Replace(level.Boxes[0]);
    level.HideCommand.Execute(null);

    // When
    level.ShowAllHiddenCommand.Execute(null);

    // Then
    Assert.Equal(2, level.Boxes.Count);
    Assert.Empty(level.HiddenBoxes);
    Assert.False(level.ShowAllHiddenCommand.CanExecute(null));
  }

  [Fact]
  public void Hide_WithNothingSelected_CannotRun()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));

    // When
    bool canHide = level.HideCommand.CanExecute(null);

    // Then
    Assert.False(canHide);
  }

  [Fact]
  public void EmptyHint_IsTheAddComponentHint()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();

    // When
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.Equal(MapText.EmptySystemHint, level.EmptyHint);
    Assert.True(level.IsEmpty);
  }

  [Fact]
  public void IsEmpty_IsFalseOnceAComponentIsAdded()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    List<string?> changedProperties = new List<string?>();
    level.PropertyChanged += (sender, args) => changedProperties.Add(args.PropertyName);

    // When
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);

    // Then
    Assert.False(level.IsEmpty);
    Assert.Contains(nameof(MapLevelViewModel.IsEmpty), changedProperties);
  }

  [Fact]
  public void Reload_ShowsTheReferencesCodeInLinesBetweenComponents_WithShowBreakdown()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddComponent(billingId, "Billing", null);
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ordersId));
    CodeBoxRef billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(billingId));
    CodeLineDto line = new CodeLineDto(orders, billing, "references code in", 3, null, IsRollUp: true);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { line }, Array.Empty<CodeCrumbDto>()));

    // When
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(Assert.Single(level.Lines));

    // Then
    MapLineViewModel shown = level.Lines[0];
    Assert.Equal(("orders", "billing"), (shown.SourceKey, shown.TargetKey));
    Assert.Equal("references code in", shown.Label);
    Assert.Equal(3, shown.Count);
    Assert.Equal(new[] { MapText.ShowBreakdown }, level.LineMenuItems.Select(item => item.Header));
  }

  [Fact]
  public void WhileReadOnly_AddEditRenameAndRemoveAreOff_OpenAndHideStayOn()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));

    // When
    openSystem.LockBy(EditLockHolder.CliCommand, new DateTimeOffset(2026, 11, 30, 10, 42, 0, TimeSpan.Zero));
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.True(level.IsReadOnly);
    Assert.False(level.AddComponentCommand.CanExecute(null));
    Assert.False(level.EditComponentCommand.CanExecute(null));
    Assert.False(level.RenameComponentCommand.CanExecute(null));
    Assert.False(level.RemoveComponentCommand.CanExecute(null));
    Assert.True(level.OpenBoxCommand.CanExecute(new BoxOpenRequest(level.Boxes[0], OpenWay.InPlace)));
    Assert.True(level.HideCommand.CanExecute(null));
  }

  [Fact]
  public void Reload_WhileShowRemovedOff_DropsAWhollyRemovedLine()
  {
    // Given
    FakeOpenSystem openSystem = MapLevelViewModelTests.ShopWithLines(planIsOpen: true, ("orders", "billing"));
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("orders")));
    CodeBoxRef billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("billing")));
    openSystem.WhollyRemovedLines.Add((orders, billing));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));
    int linesBefore = level.Lines.Count;

    // When
    level.IsShowingRemoved = false;

    // Then
    Assert.Equal(1, linesBefore);
    Assert.Empty(level.Lines);
    Assert.Equal(2, level.Boxes.Count);
  }

  [Fact]
  public void Reload_UnderAPlan_TakesDiffMarksFromTheCodeMapBox()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddComponent(billingId, "Billing", null);
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ordersId));
    CodeBoxRef billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(billingId));
    CodeBoxDto ordersBox = new CodeBoxDto(orders, "Orders", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto billingBox = new CodeBoxDto(billing, "Billing", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), new CodeMapDto(new[] { ordersBox, billingBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    openSystem.OutsidePrimaryDiffs.Add(billing);
    openSystem.OutsideDiffsLessRemoved.Add(billing);

    // When
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));

    // Then
    DiffMarksDto expected = new DiffMarksDto(false, true, true, false);
    Assert.Equal(expected, level.Boxes.Single(box => box.Id == billingId).DiffMarks);
    Assert.Equal(default, level.Boxes.Single(box => box.Id == ordersId).DiffMarks);
  }

  private static void OpenNothing(ItemId componentId)
  {
  }

  private static FakeOpenSystem NewOpenSystem()
  {
    return FakeOpenSystem.NewSystem();
  }

  [Fact]
  public void ExpandDiffs_OnTheSystemLevel_CannotRun()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));

    // When
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.False(level.ExpandDiffsCommand.CanExecute(null));
  }

  [Fact]
  public void Boxes_WithRegions_ComeFromTheCodeMap()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithARegion();

    // When
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.True(openSystem.CodeMapRequests[^1].ShowsRegions);
    Assert.Equal(new[] { RegionBoxes.KeyOf("domain"), "billing" }, level.Boxes.Select(box => box.Key));
    MapBoxViewModel orders = Assert.Single(level.Boxes[0].Children);
    Assert.Equal("orders", orders.Key);
    Assert.Equal(ItemId.Parse("orders"), orders.Id);
  }

  [Fact]
  public void Boxes_WithRegionsTurnedOff_AreOnlyTheComponents()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithARegion();
    openSystem.AnswerCodeMap(request => request.ShowsRegions ? RegionBoxes.Map(RegionBoxes.Circle("domain")) : RegionBoxes.Map());
    CodeShowOptions options = CodeShowOptions.Default with { ShowsRegions = false };

    // When
    SystemLevelViewModel level = new SystemLevelViewModel(
      openSystem,
      new ScriptedDialogService(),
      OpenNothing,
      new MapActivity(new InlineBackgroundRunner()),
      () => options);

    // Then
    Assert.Equal(new[] { "orders", "billing" }, level.Boxes.Select(box => box.Key));
  }

  [Fact]
  public void SelectingARegion_TurnsOffTheComponentCommands()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithARegion();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.False(level.EditComponentCommand.CanExecute(null));
    Assert.False(level.RenameComponentCommand.CanExecute(null));
    Assert.False(level.RemoveComponentCommand.CanExecute(null));
    Assert.False(level.OpenSelectedComponentCommand.CanExecute(null));
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.EditComponent);
  }

  // Orders is in the Domain region; Billing isn't in any.
  private static FakeOpenSystem OpenSystemWithARegion()
  {
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    CodeBoxDto orders = RegionBoxes.Box(CodeOwnerRef.ForComponent(ItemId.Parse("orders")), "Orders");
    CodeBoxDto billing = RegionBoxes.Box(CodeOwnerRef.ForComponent(ItemId.Parse("billing")), "Billing");
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), RegionBoxes.Map(RegionBoxes.Circle("domain", orders), billing));
    return openSystem;
  }
}
