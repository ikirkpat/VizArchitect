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
  public void Reload_Refused_ShowsTheErrorMessage()
  {
    // Given
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    openSystem.AnswerMethodFlow(request => throw new DomainRuleException("Refresh this build unit to see its method flows."));
    ScriptedDialogService dialogs = new ScriptedDialogService();

    // When
    MethodFlowLevelViewModel level = NewLevel(openSystem, dialogs);

    // Then
    Assert.Equal(new[] { "Refresh this build unit to see its method flows." }, dialogs.ErrorsShown);
    Assert.Empty(level.Boxes);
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
    level.Toggle("0.0.0");

    // Then
    Assert.Equal(2, openSystem.MethodFlowRequests.Count);
    Assert.Equal(new[] { "0.0.0" }, openSystem.MethodFlowRequests[^1].Collapsed);
  }

  [Fact]
  public void Toggle_AgainOpensIt()
  {
    // Given
    FlowNodeDto save = Node("0.0.0", FlowNodeKind.MemberUse, "Save()", Save, Branch(null, Node("0.0.0.0.0", FlowNodeKind.Exit, "return", null)));
    FlowNodeDto root = Node("0", FlowNodeKind.Method, "Place()", Place, Branch(null, save));
    FakeOpenSystem openSystem = OpenSystemWithFlow(new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    MethodFlowLevelViewModel level = NewLevel(openSystem);
    level.Toggle("0.0.0");

    // When
    level.Toggle("0.0.0");

    // Then
    Assert.Empty(openSystem.MethodFlowRequests[^1].Collapsed);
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
    level.SelectedBox = level.Boxes.Single(box => box.FlowPath == "0.0.0");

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
    level.SelectedBox = level.Boxes.Single(box => box.FlowPath == "0.0.0");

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
    level.SelectedBox = level.Boxes.Single(box => box.Key == "box-0");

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
    MethodFlowLevelViewModel level = new MethodFlowLevelViewModel(openSystem, Place, dialogs, () => CodeShowOptions.Default, opener.Open, new MapActivity(new InlineBackgroundRunner()));
    level.SelectedBox = level.Boxes.Single(box => box.FlowPath == "0.0.0");

    // When
    bool isInMenu = level.BoxMenuItems.Any(item => item.Header == MapText.OpenInEditor);
    await level.OpenInEditorCommand.ExecuteAsync(null);

    // Then
    Assert.True(isInMenu);
    Assert.Equal(new OpenedCode(spot, vsCode), Assert.Single(launcher.Opened));
  }

  private static FakeOpenSystem OpenSystemWithFlow(MethodFlowDto flow)
  {
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    openSystem.ScriptMethodFlow(Place, flow);
    return openSystem;
  }

  private static MethodFlowLevelViewModel NewLevel(FakeOpenSystem openSystem, ScriptedDialogService? dialogs = null, IBackgroundRunner? runner = null)
  {
    MapActivity activity = new MapActivity(runner ?? new InlineBackgroundRunner());
    return new MethodFlowLevelViewModel(openSystem, Place, dialogs ?? new ScriptedDialogService(), () => CodeShowOptions.Default, NoCodeEditor.Open, activity);
  }

  private static FlowBranchDto Branch(string? label, params FlowNodeDto[] nodes) => new FlowBranchDto(label, nodes);

  private static FlowNodeDto Node(string path, FlowNodeKind kind, string name, CodeBoxRef? box, params FlowBranchDto[] branches)
  {
    string copyKey = box is null ? "step:" + path : "member:" + box.Value.Key!.Value;
    return new FlowNodeDto(path, copyKey, kind, name, null, box, null, branches, null, false, branches.Length > 0, null, null, null);
  }
}
