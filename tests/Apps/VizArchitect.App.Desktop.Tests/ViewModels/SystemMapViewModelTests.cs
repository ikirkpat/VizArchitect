using VizArchitect.App.Desktop.Text;
using System.Globalization;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class SystemMapViewModelTests
{
  private static readonly BuildUnitRef ApiRef = new BuildUnitRef(ItemId.Parse("orders"), ItemId.Parse("api"));

  [Fact]
  public void StatusText_IsNeverRefreshedWhenTheCodeHasNeverBeenRead()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    Assert.Equal(MapText.NeverRefreshed, map.StatusText);
  }

  [Fact]
  public void StatusText_ShowsTheLastRefreshedTimeWhenThereIsOne()
  {
    // Given
    DateTimeOffset lastRefreshedAt = new DateTimeOffset(2026, 11, 24, 9, 30, 0, TimeSpan.Zero);
    SystemDto system = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, lastRefreshedAt, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    FakeOpenSystem openSystem = new FakeOpenSystem(system, "/systems/shop", false);

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    string expected = string.Format(CultureInfo.CurrentCulture, MapText.LastRefreshedFormat, lastRefreshedAt.ToLocalTime());
    Assert.Equal(expected, map.StatusText);
  }

  [Fact]
  public async Task EditSystemDetails_WhenConfirmed_ChangesTheSystemAndMarksItUnsaved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());
    string newName = "Web shop";
    string? idShownInDialog = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      SystemDetailsDialogViewModel dialog = (SystemDetailsDialogViewModel)dialogViewModel;
      idShownInDialog = dialog.IdText;
      dialog.IdText = "web-shop";
      dialog.Name = newName;
      return dialog.Confirm();
    });

    // When
    await map.EditSystemDetailsCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("shop", idShownInDialog);
    Assert.Equal("web-shop", openSystem.Current.Id.Value);
    Assert.Equal(newName, openSystem.Current.Name);
    Assert.Equal(nameof(IOpenSystem.EditSystemDetails), openSystem.Calls[^1]);
  }

  [Fact]
  public async Task SetCodeLocation_KeptOnThisMachine_DoesNotMarkUnsaved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewSavedOpenSystem(null, null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());
    string codePath = Path.GetFullPath("/code/shop");
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeLocationDialogViewModel dialog = (CodeLocationDialogViewModel)dialogViewModel;
      dialog.CodePath = codePath;
      dialog.IsShared = false;
      return dialog.Confirm();
    });

    // When
    await map.SetCodeLocationCommand.ExecuteAsync(null);

    // Then
    Assert.False(openSystem.HasUnsavedChanges);
    Assert.Equal(codePath, openSystem.CodeLocation);
    Assert.Contains(codePath, map.CodeLocationText);
  }

  [Fact]
  public async Task SetCodeLocation_KeptShared_MarksUnsaved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewSavedOpenSystem(null, null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());
    string codePath = Path.GetFullPath("/systems/shop-code");
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeLocationDialogViewModel dialog = (CodeLocationDialogViewModel)dialogViewModel;
      dialog.CodePath = codePath;
      dialog.IsShared = true;
      return dialog.Confirm();
    });

    // When
    await map.SetCodeLocationCommand.ExecuteAsync(null);

    // Then
    Assert.True(openSystem.HasUnsavedChanges);
    Assert.Equal(codePath, openSystem.CodeLocation);
  }

  [Fact]
  public async Task SetCodeLocation_SwitchingWhichIsUsed_ChangesTheCodeLocationShown()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    string machinePath = Path.GetFullPath("/code/shop");
    FakeOpenSystem openSystem = NewSavedOpenSystem(machinePath, "../shop-code");
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());
    string sharedPath = Path.GetFullPath("/systems/shop-code");
    bool wasSwitchOffered = false;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeLocationDialogViewModel dialog = (CodeLocationDialogViewModel)dialogViewModel;
      wasSwitchOffered = dialog.HasBoth;
      dialog.CodePath = string.Empty;
      dialog.IsUsingShared = true;
      return dialog.Confirm();
    });

    // When
    await map.SetCodeLocationCommand.ExecuteAsync(null);

    // Then
    Assert.True(wasSwitchOffered);
    Assert.Equal(sharedPath, openSystem.CodeLocation);
    Assert.Contains(sharedPath, map.CodeLocationText);
  }

  [Fact]
  public void GoBack_AfterOpeningAComponent_ShowsTheSystemLevel()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    MapLevelViewModel systemLevel = map.Level;
    map.OpenComponent(ordersId);

    // When
    map.GoBackCommand.Execute(null);

    // Then
    Assert.Same(systemLevel, map.Level);
  }

  [Fact]
  public void GoBack_WithNewTab_OpensBackPlaceInNewTab()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    MapLevelViewModel systemLevel = map.Level;
    map.OpenComponent(ordersId);
    MapLevelViewModel ordersLevel = map.Level;
    MapTabViewModel origin = map.Tabs.Active;

    // When
    map.GoBackInCommand.Execute(OpenWay.NewTabInFront);

    // Then
    Assert.Equal(new[] { origin, map.Tabs.Active }, map.Tabs.Tabs);
    Assert.Same(systemLevel, map.Level);
    Assert.Same(ordersLevel, origin.Current?.Level);
    Assert.True(map.Tabs.Active.History.CanGoForward);
  }

  [Fact]
  public void GoBack_UsesActiveTabsHistoryOnly()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out ItemId billingId);
    MapTabViewModel first = map.Tabs.Active;
    map.OpenComponent(ordersId);
    map.Navigator.Open(MapPlace.World, OpenWay.NewTabInFront);
    MapPlace billingPlace = MapPlace.ForComponent(billingId);
    map.Show(billingPlace);
    map.ShowTab(first);

    // When
    map.GoBackCommand.Execute(null);

    // Then
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.DoesNotContain(map.BackPlaces, place => place.Name == "Billing");
    Assert.False(map.GoBackCommand.CanExecute(null));
  }

  [Fact]
  public void ComponentRemoved_InactiveTabOnIt_MovesToSystemLevelAndRenames()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    MapTabViewModel first = map.Tabs.Active;
    map.OpenComponent(ordersId);
    map.Navigator.Open(MapPlace.World, OpenWay.NewTabInFront);

    // When
    ((FakeOpenSystem)map.OpenSystem).RemoveComponent(ordersId);

    // Then
    Assert.IsType<SystemLevelViewModel>(first.Current?.Level);
    Assert.Equal("Shop", first.Name);
    Assert.IsType<WorldLevelViewModel>(map.Level);
    map.ShowTab(first);
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.False(map.GoBackCommand.CanExecute(null));
  }

  [Fact]
  public void ApplyViewState_CopiesViewChoicesGroupingAndLevels()
  {
    // Given
    SystemMapViewModel source = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    source.ShowsPlatformLibraries = true;
    source.ShowsExternalPackages = false;
    source.ShowsOtherBuildUnits = false;
    source.LayoutOrientation = LayoutOrientation.LeftToRight;
    source.Grouping = CodeGrouping.Folder;
    source.ToggleDiffsOnly();
    source.HideAllLabelsCommand.Execute(null);
    MapBoxViewModel ordersBox = source.Level.Boxes.Single(box => box.Key == ordersId.Value);
    source.Level.Selection.Replace(ordersBox);
    source.Level.HideCommand.Execute(null);
    SystemMapViewModel copy = new SystemMapViewModel(source.OpenSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    Assert.True(copy.ShowsPlatformLibraries);
    Assert.False(copy.ShowsExternalPackages);
    Assert.False(copy.ShowsOtherBuildUnits);
    Assert.Equal(LayoutOrientation.LeftToRight, copy.LayoutOrientation);
    Assert.Equal(CodeGrouping.Folder, copy.Grouping);
    Assert.True(copy.IsDiffsOnly);
    Assert.Equal(source.HiddenLabelPatterns, copy.HiddenLabelPatterns);
    Assert.Equal(new[] { "Orders" }, copy.Level.HiddenBoxes.Select(box => box.Name));
  }

  [Fact]
  public async Task ViewState_CopiesChangeListMode()
  {
    // Given
    SystemMapViewModel source = MapWithOrdersAndBilling(out _, out _);
    await source.PlanChanges.PickModeCommand.ExecuteAsync(ChangeListViewMode.Compact);
    ChangeListModeMemory minimalMemory = ChangeListModeMemoryTests.NewMemory(new FakeMachineSettings(), new ScriptedDialogService());
    SystemMapViewModel copy = new SystemMapViewModel(source.OpenSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner(), null, minimalMemory);
    ChangeListViewMode copyStartingMode = copy.PlanChanges.ViewMode;
    MapViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    Assert.Equal(ChangeListViewMode.Minimal, copyStartingMode);
    Assert.Equal(ChangeListViewMode.Compact, copy.PlanChanges.ViewMode);
  }

  [Fact]
  public void ApplyViewState_CopiesPrimarilyNodes()
  {
    // Given
    SystemMapViewModel source = MapWithOrdersAndBilling(out _, out _);
    source.TogglePrimarilyNodes();
    SystemMapViewModel copy = new SystemMapViewModel(source.OpenSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    Assert.True(copy.IsPrimarilyNodes);
    Assert.True(copy.Level.IsPrimarilyNodes);
  }

  [Fact]
  public void ApplyViewState_CopiesShowRemoved()
  {
    // Given
    SystemMapViewModel source = MapWithOrdersAndBilling(out _, out _);
    source.ToggleShowRemoved();
    SystemMapViewModel copy = new SystemMapViewModel(source.OpenSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    Assert.False(copy.IsShowingRemoved);
    Assert.False(copy.Level.IsShowingRemoved);
  }

  [Fact]
  public void ApplyViewState_KeepsRemovedBoxesBroughtBackByHand()
  {
    // Given
    FakeOpenSystem openSystem = MapLevelViewModelTests.ShopWithBillingRemoved();
    SystemMapViewModel source = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    source.ToggleShowRemoved();
    source.Level.Show(source.Level.HiddenBoxes.ToList());
    SystemMapViewModel copy = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    Assert.Equal(2, copy.Level.Boxes.Count);
  }

  [Fact]
  public void ApplyViewState_CopiesChangeListWidthCollapsedAndHidden()
  {
    // Given
    SystemMapViewModel source = MapWithOrdersAndBilling(out _, out _);
    double chosenWidth = 420;
    source.PlanChanges.Width = chosenWidth;
    source.PlanChanges.IsCollapsed = true;
    source.PlanChanges.HideCommand.Execute(null);
    SystemMapViewModel copy = new SystemMapViewModel(source.OpenSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    double startingWidth = copy.PlanChanges.Width;
    MapViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    Assert.Equal(PlanChangesViewModel.DefaultWidth, startingWidth);
    Assert.Equal(chosenWidth, copy.PlanChanges.Width);
    Assert.True(copy.PlanChanges.IsCollapsed);
    Assert.True(copy.PlanChanges.IsHidden);
  }

  [Fact]
  public void AfterCopy_ChangingOneWindowLeavesTheOther()
  {
    // Given
    SystemMapViewModel source = MapWithOrdersAndBilling(out ItemId ordersId, out ItemId billingId);
    SystemMapViewModel copy = new SystemMapViewModel(source.OpenSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapViewState viewState = source.ViewStateCopy();
    copy.ApplyViewState(viewState);

    // When
    source.Grouping = CodeGrouping.Folder;
    MapBoxViewModel ordersBox = source.Level.Boxes.Single(box => box.Key == ordersId.Value);
    source.Level.Selection.Replace(ordersBox);
    source.Level.HideCommand.Execute(null);

    // Then
    Assert.Equal(CodeGrouping.Namespace, copy.Grouping);
    Assert.Empty(copy.Level.HiddenBoxes);
    Assert.Equal(2, copy.Level.Boxes.Count);
  }

  [Fact]
  public void ShowTab_RestoresThatTabsSelectionAndView()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    MapTabViewModel first = map.Tabs.Active;
    MapViewSpot spot = new MapViewSpot(1.5, 20, 30);
    map.Level.Select(ordersId.Value);
    map.Level.NoteView(spot);
    map.Navigator.Open(MapPlace.World, OpenWay.NewTabInFront);
    map.Level.Selection.Clear();

    // When
    map.ShowTab(first);

    // Then
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.Equal(ordersId.Value, map.Level.Selection.SingleBox?.Key);
    Assert.Equal(spot, map.Level.PendingView);
  }

  [Fact]
  public void ShowTab_SamePlaceInTwoTabs_EachKeepsItsOwnView()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out _, out _);
    MapTabViewModel first = map.Tabs.Active;
    MapViewSpot firstSpot = new MapViewSpot(1, 0, 0);
    MapViewSpot secondSpot = new MapViewSpot(2, 50, 60);
    map.Level.NoteView(firstSpot);
    map.Navigator.OpenCurrent(OpenWay.NewTabInFront);
    map.Level.NoteView(secondSpot);

    // When
    map.ShowTab(first);

    // Then
    Assert.Equal(firstSpot, map.Level.PendingView);
    Assert.Equal(secondSpot, map.Tabs.Tabs[1].Current?.View);
  }

  [Fact]
  public void Breadcrumb_OpenInNewTab_OpensThatLevel()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    map.OpenComponent(ordersId);
    MapTabViewModel origin = map.Tabs.Active;

    // When
    map.Breadcrumbs[1].OpenInCommand.Execute(OpenWay.NewTabInFront);

    // Then
    Assert.Equal(2, map.Tabs.Tabs.Count);
    Assert.NotSame(origin, map.Tabs.Active);
    Assert.IsType<SystemLevelViewModel>(map.Level);
  }

  [Fact]
  public void JumpTo_FoundItemInNewTab_SelectsItThere()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out ItemId billingId);
    map.OpenComponent(ordersId);
    FoundItemDto found = new FoundItemDto("Billing", "component", Array.Empty<string>(), FoundPlace.ElsewhereInSystem, null, billingId, null);

    // When
    map.JumpTo(found, OpenWay.NewTabInFront);

    // Then
    Assert.Equal(2, map.Tabs.Tabs.Count);
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.Equal(billingId.Value, map.Level.Selection.SingleBox?.Key);
  }

  [Fact]
  public void GoForward_AfterGoBack_ShowsTheComponentAgain()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    map.OpenComponent(ordersId);
    MapLevelViewModel ordersLevel = map.Level;
    map.GoBackCommand.Execute(null);

    // When
    map.GoForwardCommand.Execute(null);

    // Then
    Assert.Same(ordersLevel, map.Level);
  }

  [Fact]
  public void GoBack_SelectsWhatWasSelectedOnThatVisit()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out ItemId billingId);
    map.Level.Select(ordersId.Value);
    map.OpenComponent(ordersId);
    map.GoToSystemLevelCommand.Execute(null);
    map.Level.Select(billingId.Value);
    map.GoBackCommand.Execute(null);

    // When
    map.GoBackCommand.Execute(null);

    // Then
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.Equal(ordersId.Value, map.Level.Selection.SingleBox?.Key);
  }

  [Fact]
  public void GoBack_AsksTheMapToRestoreThatVisitsView()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    MapLevelViewModel systemLevel = map.Level;
    MapViewSpot firstVisitView = new MapViewSpot(0.5, 10, 20);
    systemLevel.NoteView(firstVisitView);
    map.OpenComponent(ordersId);
    map.GoToSystemLevelCommand.Execute(null);
    systemLevel.NoteView(new MapViewSpot(2, 0, 0));
    map.GoBackCommand.Execute(null);
    List<MapViewRequest> requests = new List<MapViewRequest>();
    systemLevel.ViewRequested += (sender, request) => requests.Add(request);

    // When
    map.GoBackCommand.Execute(null);

    // Then
    Assert.Equal(new[] { MapViewRequest.RestoreView }, requests);
    Assert.Equal(firstVisitView, systemLevel.PendingView);
  }

  [Fact]
  public void GoBackTo_APlace_ShowsItsLevelWithItsSelection()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out ItemId billingId);
    map.Level.Select(ordersId.Value);
    map.OpenComponent(ordersId);
    map.OpenComponent(billingId);
    HistoryPlace systemPlace = map.BackPlaces[^1];

    // When
    map.GoBackToCommand.Execute(systemPlace);

    // Then
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.Equal(ordersId.Value, map.Level.Selection.SingleBox?.Key);
    Assert.True(map.GoForwardCommand.CanExecute(null));
  }

  [Fact]
  public void BackPlaceName_IsThatPlacesLastBreadcrumb()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    map.OpenComponent(ordersId);
    string componentCrumb = map.Breadcrumbs[^1].Text;

    // When
    map.GoToSystemLevelCommand.Execute(null);

    // Then
    Assert.Equal(componentCrumb, map.BackPlaces[0].Name);
  }

  [Fact]
  public void GoBack_ToARemovedComponent_SaysSoAndStays()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out ItemId billingId, out ScriptedDialogService dialogs);
    map.OpenComponent(ordersId);
    map.OpenComponent(billingId);
    MapLevelViewModel billingLevel = map.Level;
    ((FakeOpenSystem)map.OpenSystem).RemoveComponent(ordersId);

    // When
    map.GoBackCommand.Execute(null);

    // Then
    Assert.Same(billingLevel, map.Level);
    Assert.Equal(new[] { MapText.PlaceGone }, dialogs.ErrorsShown);
  }

  [Fact]
  public void GoBack_AfterAGonePlace_MovesPastIt()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out ItemId billingId, out _);
    map.OpenComponent(ordersId);
    map.OpenComponent(billingId);
    ((FakeOpenSystem)map.OpenSystem).RemoveComponent(ordersId);
    map.GoBackCommand.Execute(null);

    // When
    map.GoBackCommand.Execute(null);

    // Then
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.False(map.GoBackCommand.CanExecute(null));
  }

  [Fact]
  public void GoBack_ToACodeScopeGoneSinceThen_ComesBackWithItsViewAndSaysSo()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    bool isApiGone = false;
    openSystem.AnswerCodeMap(request =>
    {
      if (isApiGone && request.Scope == ApiScope())
      {
        throw new DomainRuleException("There's no such build unit.");
      }

      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    });
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());
    map.OpenComponent(ApiRef.ComponentId);
    MapLevelViewModel componentLevel = map.Level;
    MapViewSpot componentView = new MapViewSpot(1.5, 40, -20);
    componentLevel.NoteView(componentView);
    isApiGone = true;
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    List<MapViewRequest> requests = new List<MapViewRequest>();
    componentLevel.ViewRequested += (sender, request) => requests.Add(request);

    // When
    map.GoBackCommand.Execute(null);

    // Then
    Assert.Same(componentLevel, map.Level);
    Assert.Equal(new[] { MapText.PlaceGone }, dialogs.ErrorsShown);
    Assert.Equal(new[] { MapViewRequest.RestoreView }, requests);
    Assert.Equal(componentView, componentLevel.PendingView);
  }

  [Fact]
  public void GoBack_ToAPlannedMethodsFlowAfterThePlanClosed_ComesBackAndSaysSo()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    CodeBoxRef plannedSave = CodeBoxRef.ForNode(api, CodeKey.Parse("M:Shop.Order.Save"));
    FlowNodeDto root = new FlowNodeDto("0", "member:save", FlowNodeKind.Method, "Save()", null, plannedSave, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, null);
    MethodFlowDto flow = new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>());
    openSystem.AnswerMethodFlow(request => openSystem.OpenPlanId is null ? throw new DomainRuleException("There's no such member.") : flow);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenFlowLevel(plannedSave);
    map.OpenCode(ApiScope());
    MapLevelViewModel codeLevel = map.Level;
    openSystem.ClosePlan();

    // When
    map.GoBackCommand.Execute(null);

    // Then
    Assert.Same(codeLevel, map.Level);
    Assert.Equal(new[] { MapText.PlaceGone }, dialogs.ErrorsShown);
  }

  [Fact]
  public void CodeScopeGone_NotFromHistory_StillGoesUpToItsComponent()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    bool isApiGone = false;
    openSystem.AnswerCodeMap(request =>
    {
      if (isApiGone && request.Scope == ApiScope())
      {
        throw new DomainRuleException("There's no such build unit.");
      }

      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    });
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());
    isApiGone = true;

    // When
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);

    // Then
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.Equal(ApiRef.ComponentId, level.ComponentId);
    Assert.Empty(dialogs.ErrorsShown);
  }

  [Fact]
  public void FlowCantShow_NotFromHistory_SaysCoresReason()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    CodeBoxRef save = CodeBoxRef.ForNode(api, CodeKey.Parse("M:Shop.Order.Save"));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    map.OpenFlowLevel(save);

    // Then
    Assert.Equal(save, Assert.IsType<MethodFlowLevelViewModel>(map.Level).Member);
    Assert.Equal(new[] { FakeOpenSystem.NoScriptedFlowReason }, dialogs.ErrorsShown);
  }

  [Fact]
  public void GoBackCommand_WithNoEarlierPlace_CannotRun()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out _, out _);

    // When
    bool canGoBack = map.GoBackCommand.CanExecute(null);

    // Then
    Assert.False(canGoBack);
  }

  [Fact]
  public void GoForwardCommand_WithoutGoingBack_CannotRun()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    map.OpenComponent(ordersId);

    // When
    bool canGoForward = map.GoForwardCommand.CanExecute(null);

    // Then
    Assert.False(canGoForward);
  }

  [Fact]
  public void JumpToFoundItem_AddsAPlace()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    CodeScopeRef shopLevel = CodeScopeRef.ForBox(CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop")));
    CodeBoxRef store = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Store"));
    CodeBoxDto storeBox = new CodeBoxDto(store, "Store", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(shopLevel, new CodeMapDto(new[] { storeBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapLevelViewModel systemLevel = map.Level;
    map.JumpTo(new FoundItemDto("Store", "«class»", new[] { "Orders", "Orders API", "Shop" }, FoundPlace.ElsewhereInSystem, shopLevel, null, store));

    // When
    map.GoBackCommand.Execute(null);

    // Then
    Assert.Same(systemLevel, map.Level);
  }

  [Fact]
  public void OpenPlan_AddsNoPlace()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out _, out _);
    FakeOpenSystem openSystem = (FakeOpenSystem)map.OpenSystem;
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));

    // When
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));

    // Then
    Assert.False(map.GoBackCommand.CanExecute(null));
  }

  [Fact]
  public void NotesChanged_ReloadsTheShownLevelsComments()
  {
    // Given
    FakeOpenSystem openSystem = MapLevelViewModelTests.ShopWithLines(true, ("orders", "billing"));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    openSystem.RaiseNotesChanged(CommentThreadsViewModelTests.ThreadOn("t-1", NoteTargetRef.ForItem(PlanItemRef.ForComponent(ItemId.Parse("orders")))));

    // Then
    Assert.Single(map.Level.Comments.Threads);
  }

  [Fact]
  public void NotesChanged_ReloadsTheCommentsList()
  {
    // Given
    FakeOpenSystem openSystem = MapLevelViewModelTests.ShopWithLines(true, ("orders", "billing"));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    openSystem.ListedThreads = new[] { PlanCommentsViewModelTests.Listed("t-1") };

    // When
    openSystem.RaiseNotesChanged();

    // Then
    Assert.Single(map.PlanChanges.Comments.Rows);
  }

  [Fact]
  public void ShowThread_ShowsInTheWorld_GoesToTheWorldLevel()
  {
    // Given
    SystemMapViewModel map = new SystemMapViewModel(OpenSystemWithApi(), new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    map.ShowThread(ListedShowingIn(null));

    // Then
    Assert.IsType<WorldLevelViewModel>(map.Level);
  }

  [Fact]
  public void ShowThread_ShowsInTheSystem_GoesToTheSystemLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenComponent(ApiRef.ComponentId);

    // When
    map.ShowThread(ListedShowingIn(PlanItemRef.ForSystem(openSystem.Current.Id)));

    // Then
    Assert.IsType<SystemLevelViewModel>(map.Level);
  }

  [Fact]
  public void ShowThread_ShowsInAComponent_GoesToItsLevel()
  {
    // Given
    SystemMapViewModel map = new SystemMapViewModel(OpenSystemWithApi(), new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    map.ShowThread(ListedShowingIn(PlanItemRef.ForComponent(ApiRef.ComponentId)));

    // Then
    Assert.Equal(ApiRef.ComponentId, Assert.IsType<ComponentLevelViewModel>(map.Level).ComponentId);
  }

  [Fact]
  public void ShowThread_ShowsInABox_GoesToItsCodeLevel()
  {
    // Given
    SystemMapViewModel map = new SystemMapViewModel(OpenSystemWithApi(), new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    map.ShowThread(ListedShowingIn(PlanItemRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id)));

    // Then
    Assert.Equal(ApiScope(), Assert.IsType<CodeLevelViewModel>(map.Level).Scope);
  }

  [Fact]
  public void ShowThread_OnARegion_ShowsRegions()
  {
    // Given
    SystemMapViewModel map = new SystemMapViewModel(OpenSystemWithApi(), new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    NoteTargetRef domain = NoteTargetRef.ForItem(PlanItemRef.ForRegion(ItemId.Parse("domain")));
    map.IsShowingRegions = false;

    // When
    map.ShowThread(ListedOn(domain));

    // Then
    Assert.True(map.IsShowingRegions);
  }

  [Fact]
  public void ShowThread_OnAComponent_LeavesRegionsOff()
  {
    // Given
    SystemMapViewModel map = new SystemMapViewModel(OpenSystemWithApi(), new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    NoteTargetRef component = NoteTargetRef.ForItem(PlanItemRef.ForComponent(ApiRef.ComponentId));
    map.IsShowingRegions = false;

    // When
    map.ShowThread(ListedOn(component));

    // Then
    Assert.False(map.IsShowingRegions);
  }

  [Fact]
  public void ShowThread_ShowsInAMember_GoesToItsFlowLevel()
  {
    // Given
    SystemMapViewModel map = new SystemMapViewModel(OpenSystemWithApi(), new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    CodeBoxRef save = CodeBoxRef.ForNode(api, CodeKey.Parse("M:Shop.Order.Save"));

    // When
    map.ShowThread(ListedShowingIn(PlanItemRef.ForBox(ItemKind.Member, save)));

    // Then
    Assert.Equal(save, Assert.IsType<MethodFlowLevelViewModel>(map.Level).Member);
  }

  [Fact]
  public void ShowThread_OpensTheThreadAloneOnThatLevel()
  {
    // Given
    FakeOpenSystem openSystem = MapLevelViewModelTests.ShopWithLines(true, ("orders", "billing"));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenComponent(ItemId.Parse("orders"));
    ThreadDto thread = CommentThreadsViewModelTests.ThreadOn("t-1", NoteTargetRef.ForItem(PlanItemRef.ForComponent(ItemId.Parse("orders"))));
    openSystem.RaiseNotesChanged(thread);
    ListedThreadDto listed = new ListedThreadDto(thread, Array.Empty<NamedTargetDto>(), null, new ThreadViewRef(PlanItemRef.ForSystem(openSystem.Current.Id)));

    // When
    map.ShowThread(listed);

    // Then
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.Equal(new[] { "t-1" }, map.Level.Comments.OpenThreadIds);
    Assert.True(map.Level.Selection.Contains("orders"));
  }

  [Fact]
  public void PlanOpened_ReloadsComments()
  {
    // Given
    FakeOpenSystem openSystem = MapLevelViewModelTests.ShopWithLines(false, ("orders", "billing"));
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    openSystem.RaiseNotesChanged(CommentThreadsViewModelTests.ThreadOn("t-1", NoteTargetRef.ForItem(PlanItemRef.ForComponent(ItemId.Parse("orders")))));
    bool hadThreads = map.Level.Comments.Threads.Count > 0;

    // When
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));

    // Then
    Assert.False(hadThreads);
    Assert.Single(map.Level.Comments.Threads);
  }

  /// <summary>Makes a map of a new system with Orders and Billing components.</summary>
  internal static SystemMapViewModel MapWithOrdersAndBilling(out ItemId ordersId, out ItemId billingId)
  {
    return MapWithOrdersAndBilling(out ordersId, out billingId, out _);
  }

  private static SystemMapViewModel MapWithOrdersAndBilling(out ItemId ordersId, out ItemId billingId, out ScriptedDialogService dialogs)
  {
    FakeOpenSystem openSystem = NewOpenSystem();
    ordersId = ItemId.Parse("orders");
    billingId = ItemId.Parse("billing");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddComponent(billingId, "Billing", null);
    dialogs = new ScriptedDialogService();
    return new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());
  }

  [Fact]
  public void OpenComponent_ReusesTheSameLevelWhenOpenedAgain()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenComponent(ordersId);
    MapLevelViewModel firstTime = map.Level;

    // When
    map.OpenComponent(ordersId);

    // Then
    Assert.Same(firstTime, map.Level);
  }

  [Fact]
  public void New_StartsOnTheSystemLevel_WithWorldThenTheSystemInTheBreadcrumbs()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    Assert.IsType<SystemLevelViewModel>(map.Level);
    Assert.Equal(new[] { MapText.World, "Shop" }, map.Breadcrumbs.Select(crumb => crumb.Text));
    Assert.Equal(new[] { false, true }, map.Breadcrumbs.Select(crumb => crumb.IsCurrent));
  }

  [Fact]
  public void GoToWorld_ShowsTheWorldLevel()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    map.GoToWorldCommand.Execute(null);

    // Then
    Assert.IsType<WorldLevelViewModel>(map.Level);
    BreadcrumbViewModel crumb = Assert.Single(map.Breadcrumbs);
    Assert.Equal(MapText.World, crumb.Text);
    Assert.True(crumb.IsCurrent);
  }

  [Fact]
  public void Breadcrumbs_InAComponent_AreWorldThenTheSystemThenTheComponent()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    map.OpenComponent(ordersId);

    // Then
    Assert.Equal(new[] { MapText.World, "Shop", "Orders" }, map.Breadcrumbs.Select(crumb => crumb.Text));
    Assert.Equal(new[] { false, false, true }, map.Breadcrumbs.Select(crumb => crumb.IsCurrent));
  }

  [Fact]
  public void GoToSystemLevel_ShowsTheSystemLevel()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapLevelViewModel systemLevel = map.Level;
    map.OpenComponent(ordersId);

    // When
    map.Breadcrumbs[1].Command.Execute(null);

    // Then
    Assert.Same(systemLevel, map.Level);
    Assert.Equal(2, map.Breadcrumbs.Count);
  }

  [Fact]
  public void Breadcrumbs_FollowASystemRename()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    openSystem.EditSystemDetails(ItemId.Parse("shop"), "Store", null);

    // Then
    Assert.Equal("Store", map.Breadcrumbs[1].Text);
  }

  [Fact]
  public void RemovingAComponent_DropsItsLevel()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenComponent(ordersId);
    MapLevelViewModel firstLevel = map.Level;
    map.GoToSystemLevelCommand.Execute(null);
    openSystem.RemoveComponent(ordersId);
    openSystem.AddComponent(ordersId, "Orders again", null);

    // When
    map.OpenComponent(ordersId);

    // Then
    Assert.NotSame(firstLevel, map.Level);
  }

  [Fact]
  public void ChangingAComponentsId_KeepsItsLevelUnderTheNewId()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-service");
    openSystem.AddComponent(oldId, "Orders", null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenComponent(oldId);
    ComponentLevelViewModel firstLevel = (ComponentLevelViewModel)map.Level;
    map.GoToSystemLevelCommand.Execute(null);
    openSystem.EditComponent(oldId, newId, "Orders service", null);

    // When
    map.OpenComponent(newId);

    // Then
    Assert.Same(firstLevel, map.Level);
    Assert.Equal(newId, firstLevel.ComponentId);
  }

  [Fact]
  public void OnFolderChanged_ReloadsEveryLevel_AndGoesUpWhenTheShownLevelsItemIsGone()
  {
    // Given
    FakeOpenSystem openSystem = NewSavedOpenSystem(null, null);
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.Save(null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapLevelViewModel systemLevel = map.Level;
    map.OpenComponent(ordersId);
    ComponentDto billing = new ComponentDto(ItemId.Parse("billing"), "Billing", null, Array.Empty<BuildUnitDto>());
    SystemDto savedByOtherApp = openSystem.Current with { Components = new[] { billing } };

    // When
    openSystem.RaiseFolderChanged(savedByOtherApp);

    // Then
    Assert.Same(systemLevel, map.Level);
    Assert.Equal(new[] { "billing" }, map.Level.Boxes.Select(box => box.Key));
    Assert.Equal(2, map.Breadcrumbs.Count);
  }

  [Fact]
  public async Task StatusBar_ReReadsTheCodeLocationOnChanged()
  {
    // Given
    FakeOpenSystem openSystem = NewSavedOpenSystem(null, null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    List<string?> changedProperties = new List<string?>();
    map.PropertyChanged += (sender, args) => changedProperties.Add(args.PropertyName);

    // When
    await openSystem.SetMachineCodeLocation("/code/shop");

    // Then
    Assert.Contains(nameof(SystemMapViewModel.CodeLocationText), changedProperties);
    Assert.Contains("/code/shop", map.CodeLocationText);
  }

  private static FakeOpenSystem NewSavedOpenSystem(string? machinePath, string? sharedPath)
  {
    SystemDto system = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    string folderPath = Path.GetFullPath("/systems/shop");
    FakeOpenSystem openSystem = new FakeOpenSystem(system, folderPath, false);
    openSystem.StartWithCodeLocations(machinePath, sharedPath, null);
    return openSystem;
  }

  [Fact]
  public void TurningTheViewOffOrRemovingTheRegion_MovesItsTabsUp()
  {
    // Given
    ItemId outerId = ItemId.Parse("outer");
    ItemId innerId = ItemId.Parse("inner");
    CodeCrumbDto outer = new CodeCrumbDto("Outer", MapPlace.ForRegion(outerId).Scope!.Value);
    CodeCrumbDto inner = new CodeCrumbDto("Inner", MapPlace.ForRegion(innerId).Scope!.Value);
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddRegion(outerId, "Outer", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    openSystem.AddRegion(innerId, "Inner", null, RegionShape.Circle, false, null, outerId, null, CodeScopeRef.ForSystem(), null);
    openSystem.AnswerCodeMap(request => RegionBoxes.Map() with { Path = request.Scope == inner.Scope ? new[] { outer, inner } : new[] { outer } });
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.Show(MapPlace.ForRegion(innerId));
    MapTabViewModel behind = map.Tabs.Active;
    map.OpenTab(MapPlace.ForRegion(innerId), true, null);

    // When
    openSystem.RemoveRegion(innerId);
    List<MapPlace> afterRemoving = new[] { behind.Current!.Level, map.Level }.Select(map.PlaceOf).ToList();
    map.IsShowingRegions = false;
    List<MapPlace> afterTurningOff = new[] { behind.Current!.Level, map.Level }.Select(map.PlaceOf).ToList();
    map.Show(MapPlace.ForRegion(outerId));

    // Then
    Assert.Equal(new[] { MapPlace.ForRegion(outerId), MapPlace.ForRegion(outerId) }, afterRemoving);
    Assert.Equal(new[] { MapPlace.SystemLevel, MapPlace.SystemLevel }, afterTurningOff);
    Assert.Equal(MapPlace.SystemLevel, map.PlaceOf(map.Level));
  }

  [Fact]
  public void EditRegion_WithANewId_KeepsItsLevelOpen()
  {
    // Given
    ItemId oldId = ItemId.Parse("outer");
    ItemId newId = ItemId.Parse("domain");
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddRegion(oldId, "Outer", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.Show(MapPlace.ForRegion(oldId));
    MapLevelViewModel level = map.Level;

    // When
    openSystem.EditRegion(oldId, newId, "Domain", null, RegionShape.Circle, false, RegionBoxes.Color);

    // Then
    Assert.Same(level, map.Level);
    Assert.Equal(MapPlace.ForRegion(newId), map.PlaceOf(level));
    Assert.Same(level, map.LevelFor(MapPlace.ForRegion(newId)));
  }

  private static FakeOpenSystem NewOpenSystem()
  {
    return FakeOpenSystem.NewSystem();
  }

  [Fact]
  public async Task GenerateCode_IsGeneratingWhileRunning()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    openSystem.GenerateGate = new TaskCompletionSource();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    Task run = map.GenerateCode(new[] { ApiRef });
    bool isGeneratingDuring = map.IsGenerating;
    openSystem.GenerateGate.SetResult();
    await run;

    // Then
    Assert.True(isGeneratingDuring);
    Assert.False(map.IsGenerating);
    Assert.Equal(new[] { ApiRef }, Assert.Single(openSystem.GenerateCodeRequests));
  }

  [Fact]
  public async Task GenerateCode_GivesTheRunTheLoadingScreensProgress()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    await map.GenerateCode(new[] { ApiRef });

    // Then
    Assert.Same(map.GenerationProgress, openSystem.LastGenerateProgress);
  }

  [Fact]
  public async Task RefreshAllCode_GivesTheRunTheLoadingScreensProgress()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    await map.RefreshAllCodeCommand.ExecuteAsync(null);

    // Then
    Assert.Same(map.GenerationProgress, openSystem.LastGenerateProgress);
  }

  [Fact]
  public async Task GenerateCode_WhenDone_ClearsTheProgress()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    openSystem.GenerateReports = new[] { new GenerationProgressDto("Orders API", 1, 0, 1, GenerationStage.ReadingMembers, "Service.Place", 1, 4) };
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    await map.GenerateCode(new[] { ApiRef });

    // Then
    Assert.Empty(map.GenerationProgress.Lines);
    Assert.Equal("", map.GenerationProgress.OverallText);
  }

  [Fact]
  public async Task GenerateCode_RequestedBuildUnitHasProblem_ShowsIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = OpenSystemWithApi();
    openSystem.FailGenerateWith(ApiRef, "It isn't restored.");
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    await map.GenerateCode(new[] { ApiRef });

    // Then
    string line = string.Format(CultureInfo.CurrentCulture, DialogText.CodeProblemLineFormat, "Orders API", "It isn't restored.");
    string expected = DialogText.CodeProblemsHeading + Environment.NewLine + line;
    Assert.Equal(new[] { expected }, dialogs.ErrorsShown);
  }

  [Fact]
  public async Task GenerateCode_DomainRuleException_ShowsError()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = OpenSystemWithApi();
    openSystem.FailNextWith("Code is already being generated.");
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs, NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    await map.GenerateCode(new[] { ApiRef });

    // Then
    Assert.Equal(new[] { "Code is already being generated." }, dialogs.ErrorsShown);
    Assert.False(map.IsGenerating);
  }

  private static ListedThreadDto ListedOn(NoteTargetRef target)
  {
    ThreadPlaceDto place = ThreadPlaceDto.OnItems(new[] { target });
    ThreadDto thread = new ThreadDto("t-1", place, CommentThreadsViewModelTests.Note("n-1"), Array.Empty<NoteDto>());
    return new ListedThreadDto(thread, Array.Empty<NamedTargetDto>(), null, new ThreadViewRef(null));
  }

  private static ListedThreadDto ListedShowingIn(PlanItemRef? scope)
  {
    ThreadDto thread = new ThreadDto("t-1", ThreadPlaceDto.InsideOf(PlanItemRef.ForComponent(ApiRef.ComponentId)), CommentThreadsViewModelTests.Note("n-1"), Array.Empty<NoteDto>());
    return new ListedThreadDto(thread, Array.Empty<NamedTargetDto>(), null, new ThreadViewRef(scope));
  }

  [Fact]
  public void ShowsNoCodeArtifactsHint_MachineOnlyBuildUnitsWithoutCode_IsShown()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, Path.GetFullPath("/artifacts/shop"));

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    Assert.True(map.ShowsNoCodeArtifactsHint);
    Assert.True(map.IsNoCodeArtifactsRefreshShown);
  }

  [Fact]
  public void ShowsNoCodeArtifactsHint_ThisSystemsFiles_IsHidden()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.SystemFiles, null);

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    Assert.False(map.ShowsNoCodeArtifactsHint);
  }

  [Fact]
  public void ShowsNoCodeArtifactsHint_NoBuildUnits_IsHidden()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, Path.GetFullPath("/artifacts/shop"));

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    Assert.False(map.ShowsNoCodeArtifactsHint);
  }

  [Fact]
  public async Task ShowsNoCodeArtifactsHint_AfterRefreshAll_IsHidden()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, Path.GetFullPath("/artifacts/shop"));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    List<string?> changedProperties = new List<string?>();
    map.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

    // When
    await map.RefreshAllCodeCommand.ExecuteAsync(null);

    // Then
    Assert.False(map.ShowsNoCodeArtifactsHint);
    Assert.Contains(nameof(SystemMapViewModel.ShowsNoCodeArtifactsHint), changedProperties);
  }

  [Fact]
  public void ShowsNoCodeArtifactsHint_ReadOnly_IsShownWithoutTheButton()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, Path.GetFullPath("/artifacts/shop"));
    openSystem.LockBy(EditLockHolder.CliSession, DateTimeOffset.UnixEpoch);

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    Assert.True(map.ShowsNoCodeArtifactsHint);
    Assert.False(map.IsNoCodeArtifactsRefreshShown);
  }

  private static FakeOpenSystem OpenSystemWithApi()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddComponent(ApiRef.ComponentId, "Orders", null);
    openSystem.AddBuildUnit(ApiRef.ComponentId, ApiRef.Id, "Orders API", null, null, null);
    return openSystem;
  }

  [Fact]
  public void OpenCode_ShowsACachedLevelPerScope()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    CodeScopeRef apiScope = ApiScope();

    // When
    map.OpenCode(apiScope);
    MapLevelViewModel first = map.Level;
    map.GoToSystemLevelCommand.Execute(null);
    map.OpenCode(apiScope);

    // Then
    CodeLevelViewModel level = Assert.IsType<CodeLevelViewModel>(map.Level);
    Assert.Same(first, level);
    Assert.Equal(apiScope, level.Scope);
  }

  [Fact]
  public void Breadcrumbs_AddBuildUnitAndPath()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    CodeScopeRef namespaceScope = CodeScopeRef.ForBox(CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop")));
    CodeCrumbDto[] path = { new CodeCrumbDto("Orders API", ApiScope()), new CodeCrumbDto("Shop", namespaceScope) };
    openSystem.ScriptCodeMap(namespaceScope, new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), path));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    map.OpenCode(namespaceScope);

    // Then
    Assert.Equal(new[] { MapText.World, "Shop", "Orders", "Orders API", "Shop" }, map.Breadcrumbs.Select(crumb => crumb.Text));
    Assert.True(map.Breadcrumbs[^1].IsCurrent);
    Assert.False(map.Breadcrumbs[^2].IsCurrent);
  }

  [Fact]
  public void OpenFlowLevel_ShowsTheFlowWithTheMemberLastInTheBreadcrumbs()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    CodeBoxRef order = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Order"));
    CodeBoxRef save = CodeBoxRef.ForNode(api, CodeKey.Parse("M:Shop.Order.Save"));
    CodeCrumbDto[] path =
    {
      new CodeCrumbDto("Orders API", ApiScope()),
      new CodeCrumbDto("Order", CodeScopeRef.ForBox(order)),
      new CodeCrumbDto("Save()", CodeScopeRef.ForBox(save)),
    };
    FlowNodeDto root = new FlowNodeDto("0", "member:save", FlowNodeKind.Method, "Save()", null, save, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, null);
    openSystem.ScriptMethodFlow(save, new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), path));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // When
    map.OpenFlowLevel(save);

    // Then
    Assert.Equal(save, Assert.IsType<MethodFlowLevelViewModel>(map.Level).Member);
    Assert.Equal(new[] { MapText.World, "Shop", "Orders", "Orders API", "Order", "Save()" }, map.Breadcrumbs.Select(crumb => crumb.Text));
    Assert.True(map.Breadcrumbs[^1].IsCurrent);
  }

  [Fact]
  public void BreadcrumbClick_ShowsThatScope()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    CodeScopeRef namespaceScope = CodeScopeRef.ForBox(CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop")));
    CodeCrumbDto[] path = { new CodeCrumbDto("Orders API", ApiScope()), new CodeCrumbDto("Shop", namespaceScope) };
    openSystem.ScriptCodeMap(namespaceScope, new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), path));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(namespaceScope);

    // When
    map.Breadcrumbs[3].Command.Execute(null);

    // Then
    Assert.Equal(ApiScope(), Assert.IsType<CodeLevelViewModel>(map.Level).Scope);
  }

  [Fact]
  public void BreadcrumbClick_Component_ShowsItsLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());

    // When
    map.Breadcrumbs[2].Command.Execute(null);

    // Then
    Assert.Equal(ApiRef.ComponentId, Assert.IsType<ComponentLevelViewModel>(map.Level).ComponentId);
  }

  [Fact]
  public void OpenCode_OtherBuildUnitsNode_UsesThatBuildUnitsPath()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    ItemId billingId = ItemId.Parse("billing");
    ItemId sharedId = ItemId.Parse("shared");
    openSystem.AddComponent(billingId, "Billing", null);
    openSystem.AddBuildUnit(billingId, sharedId, "Shared", null, null, null);
    CodeOwnerRef shared = CodeOwnerRef.ForBuildUnit(billingId, sharedId);
    CodeScopeRef typeScope = CodeScopeRef.ForBox(CodeBoxRef.ForNode(shared, CodeKey.Parse("T:Shared.Money")));
    CodeCrumbDto[] path = { new CodeCrumbDto("Shared", CodeScopeRef.ForBox(CodeBoxRef.ForOwner(shared))), new CodeCrumbDto("Money", typeScope) };
    openSystem.ScriptCodeMap(typeScope, new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), path));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());

    // When
    map.OpenCode(typeScope);

    // Then
    Assert.Equal(new[] { MapText.World, "Shop", "Billing", "Shared", "Money" }, map.Breadcrumbs.Select(crumb => crumb.Text));
  }

  [Fact]
  public void JumpTo_ACodeNode_OpensTheLevelHoldingItAndSelectsItsBox()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    CodeScopeRef shopLevel = CodeScopeRef.ForBox(CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop")));
    CodeBoxRef store = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Store"));
    CodeBoxDto storeBox = new CodeBoxDto(store, "Store", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(shopLevel, new CodeMapDto(new[] { storeBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    FoundItemDto found = new FoundItemDto("Store", "«class»", new[] { "Orders", "Orders API", "Shop" }, FoundPlace.ElsewhereInSystem, shopLevel, null, store);

    // When
    map.JumpTo(found);

    // Then
    CodeLevelViewModel level = Assert.IsType<CodeLevelViewModel>(map.Level);
    Assert.Equal(shopLevel, level.Scope);
    Assert.Equal(MapBoxViewModel.KeyOf(store), level.Selection.SingleBox?.Key);
  }

  [Fact]
  public void JumpTo_ABuildUnit_OpensItsComponentsLevelAndSelectsIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    FoundItemDto found = new FoundItemDto("Orders API", "«build unit»", new[] { "Orders" }, FoundPlace.InsideCurrentLevel, CodeScopeRef.ForComponent(ApiRef.ComponentId), ApiRef.Id, null);

    // When
    map.JumpTo(found);

    // Then
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.Equal(ApiRef.ComponentId, level.ComponentId);
    Assert.Equal(ApiRef.Id.Value, level.Selection.SingleBox?.Key);
  }

  [Fact]
  public void JumpTo_AComponent_GoesToTheSystemLevelAndSelectsIt_AskingTheMapToCenterIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapLevelViewModel systemLevel = map.Level;
    List<MapViewRequest> requests = new List<MapViewRequest>();
    systemLevel.ViewRequested += (sender, request) => requests.Add(request);
    map.OpenComponent(ApiRef.ComponentId);
    FoundItemDto found = new FoundItemDto("Orders", "«component»", Array.Empty<string>(), FoundPlace.ElsewhereInSystem, null, ApiRef.ComponentId, null);

    // When
    map.JumpTo(found);

    // Then
    Assert.Same(systemLevel, map.Level);
    Assert.Equal(ApiRef.ComponentId.Value, map.Level.Selection.SingleBox?.Key);
    Assert.Equal(new[] { MapViewRequest.CenterOnSelectedBox }, requests);
  }

  [Fact]
  public void Cut_MarksThatBoxIsCutOnEveryLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrderOnTwoLevels();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ShopNamespaceScope());
    CodeLevelViewModel namespaceLevel = (CodeLevelViewModel)map.Level;
    map.OpenCode(ApiScope());
    CodeLevelViewModel apiLevel = (CodeLevelViewModel)map.Level;
    apiLevel.Selection.Replace(OrderBoxOn(apiLevel));

    // When
    apiLevel.CutCommand.Execute(null);

    // Then
    Assert.Equal(OrderRef(), map.Cut?.Node);
    Assert.Equal("Order", map.Cut?.Name);
    Assert.True(OrderBoxOn(apiLevel).IsCut);
    Assert.True(OrderBoxOn(namespaceLevel).IsCut);
  }

  [Fact]
  public void ClearCutCommand_ClearsTheCut()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrderOnTwoLevels();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());
    map.CutCode(OrderRef(), "Order");

    // When
    map.ClearCutCommand.Execute(null);

    // Then
    Assert.Null(map.Cut);
    Assert.False(OrderBoxOn(map.Level).IsCut);
  }

  [Fact]
  public void ClosingThePlan_ClearsTheCut()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrderOnTwoLevels();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());
    map.CutCode(OrderRef(), "Order");

    // When
    openSystem.ClosePlan();

    // Then
    Assert.Null(map.Cut);
    Assert.False(OrderBoxOn(map.Level).IsCut);
  }

  [Fact]
  public void CuttingAnother_ReplacesTheCut()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrderOnTwoLevels();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());
    map.CutCode(OrderRef(), "Order");
    CodeBoxRef cart = CodeBoxRef.ForNode(ApiOwner(), CodeKey.Parse("T:Shop.Cart"));

    // When
    map.CutCode(cart, "Cart");

    // Then
    Assert.Equal(cart, map.Cut?.Node);
    Assert.False(OrderBoxOn(map.Level).IsCut);
  }

  [Fact]
  public void Cut_FillsTargetsInTheBackground()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrderOnTwoLevels();
    CodeMoveTargetsDto targets = TargetsAllowingTheApi();
    openSystem.ScriptMoveTargets(targets);
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, runner);
    map.OpenCode(ApiScope());
    runner.FinishWork();

    // When
    map.CutCode(OrderRef(), "Order");

    // Then
    Assert.Null(map.Cut?.Targets);
    runner.FinishWork();
    Assert.Same(targets, map.Cut?.Targets);
  }

  [Fact]
  public void Cut_TargetsForAnItemNoLongerCut_AreDropped()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrderOnTwoLevels();
    openSystem.ScriptMoveTargets(TargetsAllowingTheApi());
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, runner);
    map.OpenCode(ApiScope());
    runner.FinishWork();
    map.CutCode(OrderRef(), "Order");
    CodeBoxRef cart = CodeBoxRef.ForNode(ApiOwner(), CodeKey.Parse("T:Shop.Cart"));
    map.CutCode(cart, "Cart");

    // When
    runner.FinishWorkAt(0);

    // Then
    Assert.Equal(cart, map.Cut?.Node);
    Assert.Null(map.Cut?.Targets);
  }

  [Fact]
  public void Changed_ClearsTargetsAndFillsThemAgain()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithOrderOnTwoLevels();
    CodeMoveTargetsDto targets = TargetsAllowingTheApi();
    openSystem.ScriptMoveTargets(targets);
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, runner);
    map.OpenCode(ApiScope());
    runner.FinishWork();
    map.CutCode(OrderRef(), "Order");
    runner.FinishWork();

    // When
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);

    // Then
    Assert.Null(map.Cut?.Targets);
    runner.FinishWork();
    Assert.Same(targets, map.Cut?.Targets);
  }

  private static FakeOpenSystem OpenSystemWithOrderOnTwoLevels()
  {
    FakeOpenSystem openSystem = OpenSystemWithApi();
    CodeBoxDto order = new CodeBoxDto(OrderRef(), "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeMapDto map = new CodeMapDto(new[] { order }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    openSystem.ScriptCodeMap(ApiScope(), map);
    openSystem.ScriptCodeMap(ShopNamespaceScope(), map);
    openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    return openSystem;
  }

  private static CodeMoveTargetsDto TargetsAllowingTheApi()
  {
    return new CodeMoveTargetsDto(new Dictionary<CodeBoxRef, string?> { [CodeBoxRef.ForOwner(ApiOwner())] = null });
  }

  private static MapBoxViewModel OrderBoxOn(MapLevelViewModel level)
  {
    return level.Boxes.Single(box => box.Name == "Order");
  }

  private static CodeOwnerRef ApiOwner() => CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);

  private static CodeBoxRef OrderRef() => CodeBoxRef.ForNode(ApiOwner(), CodeKey.Parse("T:Shop.Order"));

  private static CodeScopeRef ShopNamespaceScope() => CodeScopeRef.ForBox(CodeBoxRef.ForNode(ApiOwner(), CodeKey.Parse("N:Shop")));

  private static CodeScopeRef ApiScope()
  {
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    return CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
  }

  [Fact]
  public void NewMap_StartsAtStartingGrouping()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    openSystem.StartWithGrouping(CodeGrouping.Folder);

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    Assert.Equal(CodeGrouping.Folder, map.Grouping);
  }

  [Fact]
  public void CodeLevel_SendsWindowGroupingInRequest()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.Grouping = CodeGrouping.Folder;

    // When
    map.OpenCode(ApiScope());

    // Then
    Assert.Equal(CodeGrouping.Folder, openSystem.CodeMapRequests[^1].Grouping);
  }

  [Fact]
  public void GroupingChange_LevelOnANamespace_GoesToItsBuildUnit()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    CodeScopeRef namespaceScope = CodeScopeRef.ForBox(CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop")));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(namespaceScope);

    // When
    map.Grouping = CodeGrouping.Folder;

    // Then
    Assert.Equal(ApiScope(), Assert.IsType<CodeLevelViewModel>(map.Level).Scope);
  }

  [Fact]
  public void Commands_WhileBusy_CannotExecute()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, runner);
    bool couldEditBefore = map.EditSystemDetailsCommand.CanExecute(null);

    // When
    map.OpenComponent(ApiRef.ComponentId);

    // Then
    Assert.True(couldEditBefore);
    Assert.False(map.EditSystemDetailsCommand.CanExecute(null));
    Assert.False(map.RefreshAllCodeCommand.CanExecute(null));
    runner.FinishWork();
    Assert.True(map.EditSystemDetailsCommand.CanExecute(null));
  }

  [Fact]
  public void DropFromPalette_WhileBusy_CannotExecute()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, runner);
    PaletteItemViewModel classItem = new PaletteItemViewModel(PaletteItemKind.Code, "«class»", CodeNodeKind.Type);
    PaletteDrop drop = new PaletteDrop(classItem, new MapDropSpot(40, 60), null);

    // When
    map.OpenComponent(ApiRef.ComponentId);

    // Then
    Assert.False(map.DropFromPaletteCommand.CanExecute(drop));
    runner.FinishWork();
    Assert.True(map.DropFromPaletteCommand.CanExecute(drop));
  }

  [Fact]
  public void Close_ThenChanged_NoKeptLevelReloads()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenComponent(ApiRef.ComponentId);
    map.Close();
    int requestsAfterClose = openSystem.CodeMapRequests.Count;

    // When
    openSystem.AddBuildUnit(ApiRef.ComponentId, ItemId.Parse("worker"), "Orders worker", null, null, null);

    // Then
    Assert.Equal(requestsAfterClose, openSystem.CodeMapRequests.Count);
    Assert.Equal(new[] { "api" }, map.Level.Boxes.Select(box => box.Key));
  }

  [Fact]
  public void OpenCode_HidesThePreviousLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenComponent(ApiRef.ComponentId);
    MapLevelViewModel componentLevel = map.Level;

    // When
    map.OpenCode(ApiScope());

    // Then
    Assert.False(componentLevel.IsShown);
    Assert.True(map.Level.IsShown);
  }

  [Fact]
  public void OpenComponent_AgainAfterAChange_ReloadsIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenComponent(ApiRef.ComponentId);
    map.OpenCode(ApiScope());
    openSystem.AddBuildUnit(ApiRef.ComponentId, ItemId.Parse("worker"), "Orders worker", null, null, null);
    int requestsWhileHidden = openSystem.CodeMapRequests.Count(request => request.Scope.ComponentId == ApiRef.ComponentId && request.Scope.Box is null);

    // When
    map.OpenComponent(ApiRef.ComponentId);

    // Then
    Assert.Equal(new[] { "api", "worker" }, map.Level.Boxes.Select(box => box.Key).Order());
    Assert.Equal(1, requestsWhileHidden);
  }

  [Fact]
  public void OpenCode_ScopeGone_ClosesTheLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    bool isApiGone = false;
    openSystem.AnswerCodeMap(request =>
    {
      if (isApiGone && request.Scope == ApiScope())
      {
        throw new DomainRuleException("There's no such build unit.");
      }

      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    });
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());
    CodeLevelViewModel apiLevel = (CodeLevelViewModel)map.Level;
    isApiGone = true;
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    isApiGone = false;
    int requestsAfterClose = openSystem.CodeMapRequests.Count;

    // When
    openSystem.AddComponent(ItemId.Parse("shipping"), "Shipping", null);

    // Then
    Assert.NotSame(apiLevel, map.Level);
    Assert.DoesNotContain(openSystem.CodeMapRequests.Skip(requestsAfterClose), request => request.Scope == ApiScope());
  }

  [Fact]
  public void GroupingChange_ClosesNodeLevels()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ApiRef.ComponentId, ApiRef.Id);
    CodeScopeRef namespaceScope = CodeScopeRef.ForBox(CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop")));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(namespaceScope);
    map.Grouping = CodeGrouping.Folder;
    int requestsAfterClose = openSystem.CodeMapRequests.Count;

    // When
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);

    // Then
    Assert.DoesNotContain(openSystem.CodeMapRequests.Skip(requestsAfterClose), request => request.Scope == namespaceScope);
  }

  [Fact]
  public void ShowsPlatformLibraries_FalseByDefault_LevelsPassIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());
    bool shownAtFirst = openSystem.CodeMapRequests[^1].ShowsPlatformLibraries;

    // When
    map.ShowsPlatformLibraries = true;

    // Then
    Assert.False(shownAtFirst);
    Assert.True(openSystem.CodeMapRequests[^1].ShowsPlatformLibraries);
    map.OpenComponent(ApiRef.ComponentId);
    Assert.True(openSystem.CodeMapRequests[^1].ShowsPlatformLibraries);
  }

  [Fact]
  public void ShowsExternalPackages_TrueByDefault_LevelsPassIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());
    bool shownAtFirst = openSystem.CodeMapRequests[^1].ShowsExternalPackages;

    // When
    map.ShowsExternalPackages = false;

    // Then
    Assert.True(shownAtFirst);
    Assert.False(openSystem.CodeMapRequests[^1].ShowsExternalPackages);
    map.OpenComponent(ApiRef.ComponentId);
    Assert.False(openSystem.CodeMapRequests[^1].ShowsExternalPackages);
  }

  [Fact]
  public void ToggleDiffsOnly_SetsItOnEveryKeptLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapLevelViewModel systemLevel = map.Level;
    map.OpenComponent(ApiRef.ComponentId);
    MapLevelViewModel componentLevel = map.Level;

    // When
    map.ToggleDiffsOnly();
    map.OpenCode(ApiScope());
    MapLevelViewModel codeLevel = map.Level;

    // Then
    Assert.True(map.IsDiffsOnly);
    Assert.True(systemLevel.IsDiffsOnly);
    Assert.True(componentLevel.IsDiffsOnly);
    Assert.True(codeLevel.IsDiffsOnly);
  }

  [Fact]
  public void TogglePrimarilyNodes_SetsItOnEveryKeptLevelAndNewOnes()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapLevelViewModel systemLevel = map.Level;
    map.OpenComponent(ApiRef.ComponentId);
    MapLevelViewModel componentLevel = map.Level;
    bool isOnAtFirst = map.IsPrimarilyNodes;

    // When
    map.TogglePrimarilyNodes();
    map.OpenCode(ApiScope());
    MapLevelViewModel codeLevel = map.Level;

    // Then
    Assert.False(isOnAtFirst);
    Assert.True(map.IsPrimarilyNodes);
    Assert.True(systemLevel.IsPrimarilyNodes);
    Assert.True(componentLevel.IsPrimarilyNodes);
    Assert.True(codeLevel.IsPrimarilyNodes);
  }

  [Fact]
  public void IsShowingRemoved_StartsOn()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    Assert.True(map.IsShowingRemoved);
    Assert.True(map.Level.IsShowingRemoved);
  }

  [Fact]
  public void ToggleShowRemoved_SetsItOnEveryKeptLevelAndNewOnes()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapLevelViewModel systemLevel = map.Level;
    map.OpenComponent(ApiRef.ComponentId);
    MapLevelViewModel componentLevel = map.Level;

    // When
    map.ToggleShowRemoved();
    map.OpenCode(ApiScope());
    MapLevelViewModel codeLevel = map.Level;

    // Then
    Assert.False(map.IsShowingRemoved);
    Assert.False(systemLevel.IsShowingRemoved);
    Assert.False(componentLevel.IsShowingRemoved);
    Assert.False(codeLevel.IsShowingRemoved);
  }

  [Fact]
  public void ToggleShowRemoved_ReloadsTheShownLevelRightAway()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());
    int readsBefore = openSystem.CodeMapRequests.Count(request => request.Scope == ApiScope());

    // When
    map.ToggleShowRemoved();

    // Then
    int readsAfter = openSystem.CodeMapRequests.Count(request => request.Scope == ApiScope());
    Assert.False(map.IsDiffsOnly);
    Assert.Equal(readsBefore + 1, readsAfter);
  }

  [Fact]
  public void ShowAllHidden_WhileShowRemovedOff_TurnsShowRemovedOnEverywhere()
  {
    // Given
    FakeOpenSystem openSystem = MapLevelViewModelTests.ShopWithBillingRemoved();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapLevelViewModel worldLevel = map.LevelFor(MapPlace.World);
    map.ToggleShowRemoved();

    // When
    map.Level.ShowAllHiddenCommand.Execute(null);

    // Then
    Assert.True(map.IsShowingRemoved);
    Assert.True(worldLevel.IsShowingRemoved);
    Assert.Equal(2, map.Level.Boxes.Count);
  }

  [Fact]
  public void ClosePlan_WhilePrimarilyNodes_KeepsItOn()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    OpenPlans(openSystem, "add-payments");
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.TogglePrimarilyNodes();

    // When
    openSystem.ClosePlan();

    // Then
    Assert.True(map.IsPrimarilyNodes);
    Assert.True(map.Level.IsPrimarilyNodes);
  }

  [Fact]
  public void ClosePlan_WhileShowRemovedOff_KeepsItOff()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    OpenPlans(openSystem, "add-payments");
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.ToggleShowRemoved();

    // When
    openSystem.ClosePlan();

    // Then
    Assert.False(map.IsShowingRemoved);
    Assert.False(map.Level.IsShowingRemoved);
  }

  [Fact]
  public void ClosePlan_WhileDiffsOnly_TurnsItOffOnEveryLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    OpenPlans(openSystem, "add-payments");
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapLevelViewModel systemLevel = map.Level;
    map.OpenComponent(ApiRef.ComponentId);
    MapLevelViewModel componentLevel = map.Level;
    map.ToggleDiffsOnly();

    // When
    openSystem.ClosePlan();

    // Then
    Assert.False(map.IsDiffsOnly);
    Assert.False(systemLevel.IsDiffsOnly);
    Assert.False(componentLevel.IsDiffsOnly);
  }

  [Fact]
  public void OpenAnotherPlan_WhileDiffsOnly_KeepsItOn()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    OpenPlans(openSystem, "add-payments", "tidy-up");
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.ToggleDiffsOnly();

    // When
    openSystem.OpenPlan(FakePlans.InPlansFolder(ItemId.Parse("tidy-up")));

    // Then
    Assert.True(map.IsDiffsOnly);
    Assert.True(map.Level.IsDiffsOnly);
  }

  [Fact]
  public void ShowAllHidden_WhileDiffsOnly_TurnsItOffOnEveryLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    OpenPlans(openSystem, "add-payments");
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapLevelViewModel systemLevel = map.Level;
    map.OpenComponent(ApiRef.ComponentId);
    map.ToggleDiffsOnly();
    systemLevel.Selection.Replace(systemLevel.Boxes[0]);
    systemLevel.HideCommand.Execute(null);

    // When
    systemLevel.ShowAllHiddenCommand.Execute(null);

    // Then
    Assert.False(map.IsDiffsOnly);
    Assert.False(map.Level.IsDiffsOnly);
  }

  // Gives the system these plans and opens the first.
  private static void OpenPlans(FakeOpenSystem openSystem, params string[] planIds)
  {
    PlanDto[] plans = planIds
      .Select(id => new PlanDto(ItemId.Parse(id), id, null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(ItemId.Parse(id)), null))
      .ToArray();
    openSystem.StartWithPlans(plans);
    openSystem.OpenPlan(plans[0].Ref);
  }

  [Fact]
  public void IsShowingRegions_StartsOnAndReloadsTheLevelWhenChanged()
  {
    // Given
    SystemMapViewModel map = MapWithOrdersAndBilling(out ItemId ordersId, out _);
    FakeOpenSystem openSystem = (FakeOpenSystem)map.OpenSystem;
    CodeBoxDto orders = RegionBoxes.Box(CodeOwnerRef.ForComponent(ordersId), "Orders");
    openSystem.AnswerCodeMap(request => request.ShowsRegions ? RegionBoxes.Map(RegionBoxes.Circle("domain", orders)) : RegionBoxes.Map());
    map.Level.Refresh();
    bool isOnAtFirst = map.IsShowingRegions;
    IEnumerable<string> keysAtFirst = map.Level.Boxes.Select(box => box.Key).ToList();

    // When
    map.IsShowingRegions = false;
    IEnumerable<string> keysWhenOff = map.Level.Boxes.Select(box => box.Key).ToList();
    map.IsShowingRegions = true;

    // Then
    Assert.True(isOnAtFirst);
    Assert.Contains(RegionBoxes.KeyOf("domain"), keysAtFirst);
    Assert.DoesNotContain(RegionBoxes.KeyOf("domain"), keysWhenOff);
    Assert.Contains(ordersId.Value, keysWhenOff);
    Assert.Contains(map.Level.Boxes, box => box.Key == RegionBoxes.KeyOf("domain"));
  }

  [Fact]
  public void ASplitWindow_CopiesIsShowingRegions()
  {
    // Given
    SystemMapViewModel source = MapWithOrdersAndBilling(out _, out _);
    source.IsShowingRegions = false;
    SystemMapViewModel copy = new SystemMapViewModel(source.OpenSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    MapViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    Assert.False(copy.IsShowingRegions);
  }

  [Fact]
  public void ShowsOtherBuildUnits_TrueByDefault_CodeLevelsPassIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.OpenCode(ApiScope());
    bool shownAtFirst = openSystem.CodeMapRequests[^1].ShowsOtherBuildUnits;

    // When
    map.ShowsOtherBuildUnits = false;

    // Then
    Assert.True(shownAtFirst);
    Assert.False(openSystem.CodeMapRequests[^1].ShowsOtherBuildUnits);
  }

  [Fact]
  public void OpenCode_OnAComponentsBox_ShowsThatComponentsLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    CodeScopeRef componentBox = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ApiRef.ComponentId)));

    // When
    map.OpenCode(componentBox);

    // Then
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.Equal(ApiRef.ComponentId, level.ComponentId);
  }

  [Fact]
  public void LabelToggles_OnePerPattern_AllShown()
  {
    // When
    SystemMapViewModel map = new SystemMapViewModel(OpenSystemWithApi(), new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    Assert.Equal(new[] { "package reference", "calls out to", "calls" }, map.LabelToggles.Select(toggle => toggle.Name));
    Assert.All(map.LabelToggles, toggle => Assert.True(toggle.IsShown));
    Assert.Empty(map.HiddenLabelPatterns);
  }

  [Fact]
  public void ToggleLabel_HidesThatPatternsLabels_ThenShowsThemAgain()
  {
    // Given
    SystemMapViewModel map = new SystemMapViewModel(OpenSystemWithApi(), new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    LabelToggleViewModel calls = map.LabelToggles.Single(toggle => toggle.Name == "calls");
    List<string?> changed = new List<string?>();
    map.PropertyChanged += (sender, args) => changed.Add(args.PropertyName);

    // When
    calls.ToggleCommand.Execute(null);
    IReadOnlyCollection<string> hidden = map.HiddenLabelPatterns;
    bool isShownAfterHiding = calls.IsShown;
    calls.ToggleCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "calls" }, hidden);
    Assert.False(isShownAfterHiding);
    Assert.True(calls.IsShown);
    Assert.Empty(map.HiddenLabelPatterns);
    Assert.Contains(nameof(SystemMapViewModel.HiddenLabelPatterns), changed);
  }

  [Fact]
  public void HideAllLabels_HidesEveryPatternsLabels_AndShowAllLabelsShowsThemAgain()
  {
    // Given
    SystemMapViewModel map = new SystemMapViewModel(OpenSystemWithApi(), new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.LabelToggles.Single(toggle => toggle.Name == "calls").ToggleCommand.Execute(null);

    // When
    map.HideAllLabelsCommand.Execute(null);
    IReadOnlyCollection<string> hidden = map.HiddenLabelPatterns;
    bool isAnyShownAfterHiding = map.LabelToggles.Any(toggle => toggle.IsShown);
    map.ShowAllLabelsCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "package reference", "calls out to", "calls" }, hidden);
    Assert.False(isAnyShownAfterHiding);
    Assert.All(map.LabelToggles, toggle => Assert.True(toggle.IsShown));
    Assert.Empty(map.HiddenLabelPatterns);
  }

  [Fact]
  public void LineLabelsMenu_ListsHideAllAndShowAllBeforeThePatterns()
  {
    // When
    SystemMapViewModel map = new SystemMapViewModel(OpenSystemWithApi(), new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());

    // Then
    string[] expected = { WindowText.HideAllLineLabels, WindowText.ShowAllLineLabels, "package reference", "calls out to", "calls" };
    Assert.Equal(expected, map.LineLabelsMenu.Select(entry => entry.Name));
    Assert.False(map.LineLabelsMenu[0].IsShown);
    Assert.False(map.LineLabelsMenu[1].IsShown);
  }
}
