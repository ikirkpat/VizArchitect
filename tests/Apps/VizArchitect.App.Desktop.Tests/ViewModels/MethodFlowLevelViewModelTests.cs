using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MethodFlowLevelViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeBoxRef Place = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Service.Place"));
  private static readonly CodeBoxRef Save = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Store.Save"));
  private static readonly CodeBoxRef Load = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Store.Load"));
  private static readonly CodeBoxRef Store = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Store"));

  [Fact]
  public void Reload_ShowsNodesWithShapesAndLinesWithBranchLabels()
  {
    // Given
    FlowNodeDto save = Node("0.0.0.0.0", FlowNodeKind.MemberUse, "Save()", Save);
    FlowNodeDto exit = Node("0.0.0.1.0", FlowNodeKind.Exit, "return", null);
    FlowNodeDto decision = Node("0.0.0", FlowNodeKind.Decision, "ok", null, Branch("ok", save), Branch("else", exit));
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, decision));
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));

    // When
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // Then
    Assert.Equal(new[] { BoxShape.Member, BoxShape.Decision, BoxShape.Member, BoxShape.Exit }, level.Boxes.Select(box => box.Shape));
    Assert.Equal(new[] { "Place()", "ok", "Save()", "return" }, level.Boxes.Select(box => box.Name));
    Assert.Equal(save.CopyKey, level.Boxes[2].CopyKey);
    Assert.Equal(
      new[] { ("0", "0.0.0", string.Empty), ("0.0.0", "0.0.0.0.0", "ok"), ("0.0.0", "0.0.0.1.0", "else") },
      level.Lines.Select(line => (line.SourceKey, line.TargetKey, line.Label)));
  }

  [Fact]
  public void Reload_ArrowBack_IsALineToTheEarlierNode()
  {
    // Given
    FlowNodeDto back = Node("0.0.0.0.0", FlowNodeKind.ArrowBack, "Place()", Place) with { LoopsBackTo = "0" };
    FlowNodeDto save = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save, Branch(null, back));
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, save));
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));

    // When
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // Then
    MapLineViewModel arrowBack = Assert.Single(level.Lines, line => line.IsArrowBack);
    Assert.Equal(("0.0.0.0.0", "0"), (arrowBack.SourceKey, arrowBack.TargetKey));
  }

  [Fact]
  public void Reload_ClassBox_IsAFrameAroundItsMembers()
  {
    // Given
    FlowNodeDto save = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save) with { ClassBoxId = "box-0" };
    FlowNodeDto load = Node("0.0.1", FlowNodeKind.MemberUse, "Load()", Load) with { ClassBoxId = "box-0" };
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, save, load));
    FlowClassBoxDto store = new FlowClassBoxDto("box-0", "Orders API › Shop.Store", Store, "type:store", null);
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, new[] { store }, Array.Empty<CodeCrumbDto>()));

    // When
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // Then
    MapBoxViewModel frame = Assert.Single(level.Boxes, box => box.Shape == BoxShape.ClassBox);
    Assert.Equal("Orders API › Shop.Store", frame.Name);
    Assert.Equal("type:store", frame.CopyKey);
    Assert.Equal(new[] { "Save()", "Load()" }, level.Boxes.Where(box => box.ClassBoxId == frame.Key).Select(box => box.Name));
  }

  [Fact]
  public void OpenBox_ClassBoxOfOwnType_OpensThatTypesCodeLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlow(FlowWithClassBoxFor(Store));
    List<CodeScopeRef> openedScopes = new List<CodeScopeRef>();
    MethodFlowLevelViewModel level = NewLevel(openSystem, openCode: openedScopes.Add);
    MapBoxViewModel frame = level.Boxes.Single(box => box.Shape == BoxShape.ClassBox);

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(frame, OpenWay.InPlace));

    // Then
    Assert.Equal(new[] { CodeScopeRef.ForBox(Store) }, openedScopes);
  }

  [Fact]
  public void OpenBox_NewTabInFront_AsksNavigatorWithPlace()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlow(FlowWithClassBoxFor(Store));
    List<CodeScopeRef> openedInPlace = new List<CodeScopeRef>();
    List<(MapPlace Place, OpenWay Way)> openedElsewhere = new List<(MapPlace Place, OpenWay Way)>();
    MethodFlowLevelViewModel level = NewLevel(openSystem, openCode: openedInPlace.Add);
    level.OpenElsewhere = (place, way) => openedElsewhere.Add((place, way));
    MapBoxViewModel frame = level.Boxes.Single(box => box.Shape == BoxShape.ClassBox);

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(frame, OpenWay.NewTabInFront));

    // Then
    CodeScopeRef storeScope = CodeScopeRef.ForBox(Store);
    MapPlace expected = MapPlace.ForCode(storeScope);
    (MapPlace Place, OpenWay Way) opened = Assert.Single(openedElsewhere);
    Assert.Equal((expected, OpenWay.NewTabInFront), opened);
    Assert.Empty(openedInPlace);
  }

  [Fact]
  public void OpenBox_ClassBoxOfExternalType_SaysWhy()
  {
    // Given
    CodeBoxRef list = CodeBoxRef.ForNode(CodeOwnerRef.ForPackage("System.Collections 8.0.0"), CodeKey.Parse("T:System.Collections.Generic.List`1"));
    FakeOpenSystem openSystem = OpenSystemWithFlow(FlowWithClassBoxFor(list));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    List<CodeScopeRef> openedScopes = new List<CodeScopeRef>();
    MethodFlowLevelViewModel level = NewLevel(openSystem, dialogs, openCode: openedScopes.Add);
    MapBoxViewModel frame = level.Boxes.Single(box => box.Shape == BoxShape.ClassBox);

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(frame, OpenWay.InPlace));

    // Then
    Assert.Empty(openedScopes);
    Assert.Equal(new[] { MapText.ExternalClassBoxReason }, dialogs.ErrorsShown);
  }

  [Fact]
  public void OpenBoxCommand_OnAStepNode_CannotRun()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlow(FlowWithClassBoxFor(Store));
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    MapBoxViewModel saveNode = BoxAt(level, "0.0.0");

    // When
    bool canOpen = level.OpenBoxCommand.CanExecute(new BoxOpenRequest(saveNode, OpenWay.InPlace));

    // Then
    Assert.False(canOpen);
  }

  [Fact]
  public void Reload_RunsThroughMapActivity()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place);
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    MethodFlowLevelViewModel level = NewLevel(openSystem, runner: runner);
    bool wasEmptyWhileHeld = level.Boxes.Count == 0;
    bool wasBusyWhileHeld = level.IsBusy;

    // When
    runner.FinishWork();

    // Then
    Assert.True(wasEmptyWhileHeld);
    Assert.True(wasBusyWhileHeld);
    Assert.Equal("Place()", Assert.Single(level.Boxes).Name);
    Assert.False(level.IsBusy);
  }

  [Fact]
  public void Reload_BigFlow_ShowsTheBarBeforeTheBoxes()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    FakeOpenSystem openSystem = OpenSystemWithFlow(FlowOfUses(MethodFlowLevelViewModel.BarAtOnceNodeCount));
    MethodFlowLevelViewModel level = NewLevel(openSystem, runner: runner);
    MapActivity activity = level.Activity;

    // When
    runner.FinishWork();

    // Then
    Assert.True(activity.IsBarShown);
    Assert.Empty(level.Boxes);
    runner.EndDelays();
    Assert.Equal(MethodFlowLevelViewModel.BarAtOnceNodeCount + 1, level.Boxes.Count);
    Assert.False(activity.IsBarShown);
  }

  [Fact]
  public void Reload_SmallFlow_ShowsTheBoxesWithoutTheBar()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    FakeOpenSystem openSystem = OpenSystemWithFlow(FlowOfUses(3));
    MethodFlowLevelViewModel level = NewLevel(openSystem, runner: runner);

    // When
    runner.FinishWork();

    // Then
    Assert.False(level.Activity.IsBarShown);
    Assert.Equal(4, level.Boxes.Count);
  }

  [Fact]
  public void Reload_MemberGone_SetsGoneReasonWithoutShowingAnError()
  {
    // Given
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    openSystem.AnswerMethodFlow(request => throw new DomainRuleException("Refresh this build unit to see its method flows."));
    ScriptedDialogService dialogs = new ScriptedDialogService();

    // When
    MethodFlowLevelViewModel level = NewLevel(openSystem, dialogs);

    // Then
    Assert.Equal("Refresh this build unit to see its method flows.", level.GoneReason);
    Assert.Empty(dialogs.ErrorsShown);
    Assert.Empty(level.Boxes);
  }

  [Fact]
  public void Reload_GoodAfterGone_ClearsGoneReason()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringSaveFlow();
    bool isGone = true;
    MethodFlowDto flow = openSystem.MethodFlowFor(new MethodFlowRequest(Place, Array.Empty<string>(), Array.Empty<string>(), false, false));
    openSystem.AnswerMethodFlow(request => isGone ? throw new DomainRuleException("gone") : flow);
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    isGone = false;

    // When
    level.Refresh();

    // Then
    Assert.Null(level.GoneReason);
    Assert.NotEmpty(level.Boxes);
  }

  [Fact]
  public void Toggle_Path_SendsItAsCollapsedAndReloads()
  {
    // Given
    FlowNodeDto save = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save, Branch(null, Node("0.0.0.0.0", FlowNodeKind.Exit, "return", null)));
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, save));
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // When
    level.Toggle(BoxAt(level, "0.0.0"));

    // Then
    Assert.Equal(2, openSystem.MethodFlowRequests.Count);
    Assert.Equal(new[] { "0.0.0" }, openSystem.MethodFlowRequests[^1].Collapsed);
  }

  [Fact]
  public void ViewStateCopy_ThenApply_KeepsCollapsedPaths()
  {
    // Given
    FlowNodeDto save = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save, Branch(null, Node("0.0.0.0.0", FlowNodeKind.Exit, "return", null)));
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, save));
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    MethodFlowLevelViewModel source = NewLevel(openSystem);
    source.Toggle(BoxAt(source, "0.0.0"));
    MethodFlowLevelViewModel copy = NewLevel(openSystem);
    LevelViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    Assert.Equal(new[] { "0.0.0" }, openSystem.MethodFlowRequests[^1].Collapsed);
  }

  [Fact]
  public void ViewStateCopy_ThenApply_KeepsOpenedUsedMembers()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringSaveFlow();
    MethodFlowLevelViewModel source = NewLevel(openSystem);
    source.Toggle(BoxAt(source, "0.0.0"));
    MethodFlowLevelViewModel copy = NewLevel(openSystem);
    LevelViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    Assert.Equal(new[] { "0.0.0" }, openSystem.MethodFlowRequests[^1].Opened);
  }

  [Fact]
  public void Toggle_AgainOpensIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringSaveFlow();
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    level.Toggle(BoxAt(level, "0.0.0"));
    level.Toggle(BoxAt(level, "0.0.0"));

    // When
    level.Toggle(BoxAt(level, "0.0.0"));

    // Then
    Assert.Empty(openSystem.MethodFlowRequests[^1].Collapsed);
    Assert.Equal(new[] { "0.0.0" }, openSystem.MethodFlowRequests[^1].Opened);
  }

  [Fact]
  public void Reload_First_SendsNoOpenedAndNoCollapsedPaths()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringSaveFlow();

    // When
    NewLevel(openSystem);

    // Then
    MethodFlowRequest request = Assert.Single(openSystem.MethodFlowRequests);
    Assert.Empty(request.Opened);
    Assert.Empty(request.Collapsed);
    Assert.False(request.OpensUsedMembers);
  }

  [Fact]
  public void Toggle_ClosedUsedMember_AddsItToOpened()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringSaveFlow();
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // When
    level.Toggle(BoxAt(level, "0.0.0"));

    // Then
    Assert.Equal(new[] { "0.0.0" }, openSystem.MethodFlowRequests[^1].Opened);
    Assert.Empty(openSystem.MethodFlowRequests[^1].Collapsed);
  }

  [Fact]
  public void Toggle_OpenedUsedMember_RemovesItFromOpened()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringSaveFlow();
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    level.Toggle(BoxAt(level, "0.0.0"));

    // When
    level.Toggle(BoxAt(level, "0.0.0"));

    // Then
    Assert.Empty(openSystem.MethodFlowRequests[^1].Opened);
    Assert.Empty(openSystem.MethodFlowRequests[^1].Collapsed);
  }

  [Fact]
  public void Toggle_OpenDecision_AddsItToCollapsed()
  {
    // Given
    FlowNodeDto decision = Node("0.0.0", FlowNodeKind.Decision, "valid", null, Branch("valid", Node("0.0.0.0.0", FlowNodeKind.Exit, "return", null)));
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, decision));
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // When
    level.Toggle(BoxAt(level, "0.0.0"));

    // Then
    Assert.Equal(new[] { "0.0.0" }, openSystem.MethodFlowRequests[^1].Collapsed);
    Assert.Empty(openSystem.MethodFlowRequests[^1].Opened);
  }

  [Fact]
  public void CollapseCommand_OpenNode_CollapsesItsPath()
  {
    // Given
    FlowNodeDto save = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save, Branch(null, Node("0.0.0.0.0", FlowNodeKind.Exit, "return", null)));
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, save));
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    MapBoxViewModel saveBox = level.Boxes.Single(box => box.FlowPath == "0.0.0");

    // When
    bool canExpand = level.ExpandCommand.CanExecute(saveBox);
    level.CollapseCommand.Execute(saveBox);

    // Then
    Assert.False(canExpand);
    Assert.Equal(new[] { "0.0.0" }, openSystem.MethodFlowRequests[^1].Collapsed);
  }

  [Fact]
  public void Select_Node_HighlightsEveryDrawnCopy()
  {
    // Given
    FlowNodeDto firstSave = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save);
    FlowNodeDto load = Node("0.0.1", FlowNodeKind.MemberUse, "Load()", Load);
    FlowNodeDto secondSave = Node("0.0.2", FlowNodeKind.MemberUse, "Save()", Save);
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, firstSave, load, secondSave));
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // When
    level.Selection.Replace(level.Boxes.Single(box => box.FlowPath == "0.0.0"));

    // Then
    Assert.Equal(new[] { "0.0.0", "0.0.2" }, level.Boxes.Where(level.IsHighlighted).Select(box => box.Key));
  }

  [Fact]
  public void Select_Member_DoesNotHighlightClassFrames()
  {
    // Given
    FlowNodeDto save = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save) with { ClassBoxId = "box-0" };
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, save));
    FlowClassBoxDto store = new FlowClassBoxDto("box-0", "Orders API › Shop.Store", Store, "type:store", null);
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, new[] { store }, Array.Empty<CodeCrumbDto>()));
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // When
    level.Selection.Replace(level.Boxes.Single(box => box.FlowPath == "0.0.0"));

    // Then
    Assert.False(level.IsHighlighted(level.Boxes.Single(box => box.Key == "box-0")));
  }

  [Fact]
  public void Select_ClassFrame_HighlightsItsTypesFrames()
  {
    // Given
    FlowNodeDto save = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save) with { ClassBoxId = "box-0" };
    FlowNodeDto check = Node("0.0.1", FlowNodeKind.Decision, "ok", null);
    FlowNodeDto load = Node("0.0.2", FlowNodeKind.MemberUse, "Load()", Load) with { ClassBoxId = "box-1" };
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, save, check, load));
    FlowClassBoxDto first = new FlowClassBoxDto("box-0", "Orders API › Shop.Store", Store, "type:store", null);
    FlowClassBoxDto second = new FlowClassBoxDto("box-1", "Orders API › Shop.Store", Store, "type:store", null);
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, new[] { first, second }, Array.Empty<CodeCrumbDto>()));
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // When
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "box-0"));

    // Then
    Assert.Equal(new[] { "box-0", "box-1" }, level.Boxes.Where(level.IsHighlighted).Select(box => box.Key));
  }

  [Fact]
  public async Task OpenInEditor_Step_OpensItsFileAtItsLine()
  {
    // Given
    CodeSpotDto spot = new CodeSpotDto(Path.GetFullPath("/code/shop/src/Service.cs"), CodePath.Parse("src/Service.cs"), 14, null);
    FlowNodeDto decision = Node("0.0.0", FlowNodeKind.Decision, "valid", null) with { Spot = spot };
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, decision));
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    FakeMachineSettings settings = new FakeMachineSettings();
    CodeEditorDto vsCode = new CodeEditorDto(KnownCodeEditors.VsCodeId, null);
    settings.Editor = vsCode;
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ScriptedCodeEditorLauncher launcher = new ScriptedCodeEditorLauncher();
    CodeEditorOpener opener = new CodeEditorOpener(settings, launcher, new CodeEditorPicker(settings, dialogs), dialogs);
    MethodFlowLevelViewModel level = new MethodFlowLevelViewModel(openSystem, Place, dialogs, () => CodeShowOptions.Default, opener.Open, new MapActivity(new InlineBackgroundRunner()), scope => { });
    level.Selection.Replace(level.Boxes.Single(box => box.FlowPath == "0.0.0"));

    // When
    bool isInMenu = level.BoxMenuItems.Any(item => item.Header == MapText.OpenInEditor);
    await level.OpenInEditorCommand.ExecuteAsync(null);

    // Then
    Assert.True(isInMenu);
    Assert.Equal(new OpenedCode(spot, vsCode), Assert.Single(launcher.Opened));
  }

  [Fact]
  public void Drop_DecisionOnANode_AddsItAfterThatNode()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlowUnderPlan(EditableFlow());
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    PaletteItemViewModel decision = new PaletteItemViewModel(PaletteItemKind.Decision, MapText.PaletteDecision);

    // When
    PlanDraftPlace place = level.DropFromPalette(decision, new MapDropSpot(0, 0), BoxAt(level, "0.0"));

    // Then
    Assert.True(place.NeedsNoDraft);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.AddFlowStep), write.Method);
    FlowStepDraft draft = new FlowStepDraft(Place, FlowNodeKind.Decision, null, MapText.NewDecisionCondition, null, new FlowPlace(null, 0, "0"));
    Assert.Equal(draft, write.Arguments[0]);
  }

  [Fact]
  public void Drop_OnABranchLine_AddsItFirstInThatBranch()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlowUnderPlan(EditableFlow());
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    PaletteItemViewModel exit = new PaletteItemViewModel(PaletteItemKind.Exit, MapText.PaletteExit);
    MapLineViewModel paidLine = level.Lines.Single(line => line.SourceKey == "0.1" && line.Label == "paid");

    // When
    level.DropFromPalette(exit, new MapDropSpot(0, 0), null, paidLine);

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    FlowStepDraft draft = new FlowStepDraft(Place, FlowNodeKind.Exit, null, MapText.NewExitKeyword, null, new FlowPlace("1", 0, null));
    Assert.Equal(draft, write.Arguments[0]);
  }

  [Fact]
  public void Drop_MemberUse_OpensADraftInTheDetailsPanel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlowUnderPlan(EditableFlow());
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    PaletteItemViewModel memberUse = new PaletteItemViewModel(PaletteItemKind.MemberUse, MapText.PaletteMemberUse);

    // When
    PlanDraftPlace place = level.DropFromPalette(memberUse, new MapDropSpot(0, 0), BoxAt(level, "0.0"));

    // Then
    Assert.Equal(PlanDraftPlace.InFlow(Place, new FlowPlace(null, 0, "0")), place);
    Assert.Empty(openSystem.PlanWrites);
  }

  [Fact]
  public void MoveStep_OntoANode_CallsMoveFlowStep()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlowUnderPlan(EditableFlow());
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // When
    level.MoveStep(BoxAt(level, "0.2"), BoxAt(level, "0.0"));

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.MoveFlowStep), write.Method);
    Assert.Equal(new FlowStepRef(Place, "2"), write.Arguments[0]);
    Assert.Equal(new FlowPlace(null, 0, "0"), write.Arguments[1]);
  }

  [Fact]
  public async Task Remove_Step_CallsRemoveFlowStep()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlowUnderPlan(EditableFlow());
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    level.Selection.Replace(BoxAt(level, "0.0"));

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RemoveFlowStep), write.Method);
    Assert.Equal(new FlowStepRef(Place, "0"), write.Arguments[0]);
  }

  [Fact]
  public void Editing_NoPlanOrReadOnly_IsOff()
  {
    // Given
    FakeOpenSystem noPlan = OpenSystemWithFlow(EditableFlow());
    MethodFlowLevelViewModel noPlanLevel = NewLevel(noPlan);
    FakeOpenSystem readOnly = OpenSystemWithFlowUnderPlan(EditableFlow());
    readOnly.LockBy(EditLockHolder.CliSession, DateTimeOffset.UnixEpoch);
    MethodFlowLevelViewModel readOnlyLevel = NewLevel(readOnly);
    PaletteItemViewModel decision = new PaletteItemViewModel(PaletteItemKind.Decision, MapText.PaletteDecision);

    // When
    noPlanLevel.DropFromPalette(decision, new MapDropSpot(0, 0), BoxAt(noPlanLevel, "0.0"));
    readOnlyLevel.MoveStep(BoxAt(readOnlyLevel, "0.2"), BoxAt(readOnlyLevel, "0.0"));
    noPlanLevel.Selection.Replace(BoxAt(noPlanLevel, "0.0"));

    // Then
    Assert.Empty(noPlan.PlanWrites);
    Assert.Empty(readOnly.PlanWrites);
    Assert.False(noPlanLevel.RemoveSelectedCommand.CanExecute(null));
  }

  [Fact]
  public void Reload_WhileShowRemovedOff_HidesARemovedStep()
  {
    // Given
    PlanStatusDto removed = new PlanStatusDto(new[] { PlanStatus.Removed }, null);
    MethodFlowDto flow = EditableFlow();
    FlowNodeDto root = flow.Root;
    FlowBranchDto branch = root.Branches[0];
    List<FlowNodeDto> steps = branch.Nodes.Select(node => WithStatusAt(node, "0.2", removed)).ToList();

    MethodFlowDto withRemovedExit = flow with { Root = root with { Branches = new[] { branch with { Nodes = steps } } } };
    FakeOpenSystem openSystem = OpenSystemWithFlowUnderPlan(withRemovedExit);
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // When
    level.IsShowingRemoved = false;

    // Then
    Assert.DoesNotContain(level.Boxes.SelectMany(box => box.WithDescendants()), box => box.FlowPath == "0.2");
    Assert.Contains(level.Boxes.SelectMany(box => box.WithDescendants()), box => box.FlowPath == "0.0");
  }

  [Fact]
  public void Reload_UnderAPlan_CarriesDiffMarks()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlowUnderPlan(EditableFlow());
    openSystem.OutsidePrimaryDiffsFlowPaths.Add("0.2");
    openSystem.OutsideDiffsLessRemovedFlowPaths.Add("0.2");

    // When
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // Then
    DiffMarksDto expected = new DiffMarksDto(false, true, true, false);
    Assert.Equal(expected, BoxAt(level, "0.2").DiffMarks);
    Assert.Equal(default, BoxAt(level, "0.0").DiffMarks);
  }

  [Fact]
  public void NodeMenu_WhileDiffsOnlyWithAHiddenNeighbour_HasShowConnectedNodes()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlowUnderPlan(EditableFlow());
    openSystem.OutsideDiffsFlowPaths.Add("0.2");
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    level.IsDiffsOnly = true;

    // When
    level.Selection.Replace(BoxAt(level, "0"));

    // Then
    Assert.DoesNotContain(level.Boxes, box => box.FlowPath == "0.2");
    MapMenuItemViewModel item = Assert.Single(level.BoxMenuItems, candidate => candidate.Header == MapText.ShowConnectedNodes);
    Assert.Same(level.ShowConnectedNodesCommand, item.Command);
  }

  [Fact]
  public async Task CommentOnEmptySpace_IsInsideTheMember()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlowUnderPlan(EditableFlow());
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerComment("About Place");
    MethodFlowLevelViewModel level = NewLevel(openSystem, dialogs);

    // When
    await ((IAsyncRelayCommand)CommentMenuTests.CommentItem(level.MapMenuItems).Command).ExecuteAsync(null);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(ThreadPlaceDto.InsideOf(PlanItemRef.ForBox(ItemKind.Member, Place)), write.Arguments[0]);
  }

  // Place uses Save, decides on paid (with a use of Load, else nothing), then returns.
  private static MethodFlowDto EditableFlow()
  {
    FlowNodeDto load = StepNode("0.1.0.0", FlowNodeKind.MemberUse, "Load()", Load, "1.0.0");
    FlowNodeDto decision = StepNode("0.1", FlowNodeKind.Decision, "paid", null, "1", Branch("paid", load), Branch("else"));
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(
      null,
      StepNode("0.0", FlowNodeKind.MemberUse, "Save()", Save, "0"),
      decision,
      StepNode("0.2", FlowNodeKind.Exit, "return", null, "2")));
    return new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>());
  }

  private static FakeOpenSystem OpenSystemWithFlowUnderPlan(MethodFlowDto flow)
  {
    FakeOpenSystem openSystem = OpenSystemWithFlow(flow);
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    return openSystem;
  }

  private static FlowNodeDto WithStatusAt(FlowNodeDto node, string path, PlanStatusDto status)
  {
    if (node.Path != path)
    {
      return node;
    }

    return node with { PlanStatus = status };
  }

  private static MapBoxViewModel BoxAt(MethodFlowLevelViewModel level, string path) => level.Boxes.Single(box => box.FlowPath == path);

  // A node for one of Place's own steps, with that step's key.
  private static FlowNodeDto StepNode(string path, FlowNodeKind kind, string name, CodeBoxRef? box, string stepKey, params FlowBranchDto[] branches)
  {
    return Node(path, kind, name, box, branches) with { Step = new FlowStepRef(Place, stepKey) };
  }

  // The method, with this many member uses below it.
  private static MethodFlowDto FlowOfUses(int count)
  {
    FlowNodeDto[] uses = Enumerable.Range(0, count)
      .Select(index => Node("0.0." + index, FlowNodeKind.MemberUse, "Save" + index + "()", Save))
      .ToArray();
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, new FlowBranchDto(null, uses));
    return new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>());
  }

  private static FakeOpenSystem OpenSystemWithFlow(MethodFlowDto flow)
  {
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    openSystem.ScriptMethodFlow(Place, flow);
    return openSystem;
  }

  // Place() uses Save(), whose own flow (one return) is closed until Save() is in Opened, and
  // hidden while it's in Collapsed, as Core answers.
  private static FakeOpenSystem OpenSystemAnsweringSaveFlow()
  {
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    openSystem.AnswerMethodFlow(request =>
    {
      bool isCollapsed = request.Collapsed.Contains("0.0.0");
      bool isOpen = !isCollapsed && request.Opened.Contains("0.0.0");
      FlowBranchDto[] branches = isOpen ? new[] { Branch(null, Node("0.0.0.0.0", FlowNodeKind.Exit, "return", null)) } : Array.Empty<FlowBranchDto>();
      FlowNodeDto save = new FlowNodeDto("0.0.0", "member:" + Save.Key!.Value, FlowNodeKind.MemberUse, "Save()", null, Save, null, branches, null, !isOpen, true, null, null, null);
      FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, save));
      return new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>());
    });
    return openSystem;
  }

  private static MethodFlowLevelViewModel NewLevel(
    FakeOpenSystem openSystem,
    ScriptedDialogService? dialogs = null,
    IBackgroundRunner? runner = null,
    Action<CodeScopeRef>? openCode = null)
  {
    MapActivity activity = new MapActivity(runner ?? new InlineBackgroundRunner());
    Action<CodeScopeRef> usedOpenCode = openCode ?? (scope => { });
    return new MethodFlowLevelViewModel(openSystem, Place, dialogs ?? new ScriptedDialogService(), () => CodeShowOptions.Default, NoCodeEditor.Open, activity, usedOpenCode);
  }

  // Place() uses Save() inside a class box standing for the given type.
  private static MethodFlowDto FlowWithClassBoxFor(CodeBoxRef type)
  {
    FlowNodeDto save = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save) with { ClassBoxId = "box-0" };
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, save));
    FlowClassBoxDto frame = new FlowClassBoxDto("box-0", "the type", type, "type:it", null);
    return new MethodFlowDto(root, new[] { frame }, Array.Empty<CodeCrumbDto>());
  }

  private static FlowBranchDto Branch(string? label, params FlowNodeDto[] nodes) => new FlowBranchDto(label, nodes);

  private static FlowNodeDto Node(string path, FlowNodeKind kind, string name, CodeBoxRef? box, params FlowBranchDto[] branches)
  {
    string copyKey = box is null ? "step:" + path : "member:" + box.Value.Key!.Value;
    return new FlowNodeDto(path, copyKey, kind, name, null, box, null, branches, null, false, branches.Length > 0, null, null, null);
  }

  [Fact]
  public void ExpandDiffs_OnAMethodFlow_CannotRun()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithFlowUnderPlan(FlowOfUses(1));

    // When
    MethodFlowLevelViewModel level = NewLevel(openSystem);

    // Then
    Assert.False(level.ExpandDiffsCommand.CanExecute(null));
  }
}
