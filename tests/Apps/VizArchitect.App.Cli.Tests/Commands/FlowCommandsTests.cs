using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class FlowCommandsTests
{
  private const string PlaceText = "node:build-unit:core/api#M:Shop.Order.Place";
  private const string SaveText = "node:build-unit:core/api#M:Shop.Store.Save";

  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId);
  private static readonly CodeBoxRef Place = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Order.Place"));
  private static readonly CodeBoxRef Store = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Store"));
  private static readonly CodeBoxRef Save = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Store.Save"));

  [Fact]
  public async Task FlowShow_WithGroupingFolder_CrumbsGoThroughFolders()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.ScriptMethodFlow(Place, PlaceFlow());
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("flow", "show", PlaceText, "--grouping", "folder");

    // Then
    MethodFlowRequest request = Assert.Single(openSystem.MethodFlowRequests);
    Assert.Equal(CodeGrouping.Folder, request.Grouping);
  }

  [Fact]
  public async Task Show_Member_PrintsTheTreeAsJson()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.ScriptMethodFlow(Place, PlaceFlow());
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "show", PlaceText, "--platform-libraries");

    // Then
    MethodFlowRequest request = Assert.Single(openSystem.MethodFlowRequests);
    Assert.Equal(Place, request.Member);
    Assert.True(request.ShowsPlatformLibraries);
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(PlaceText, answer.Result.GetProperty("member").GetString());
    JsonElement root = answer.Result.GetProperty("root");
    Assert.Equal("method", root.GetProperty("kind").GetString());
    JsonElement branch = Assert.Single(root.GetProperty("branches").EnumerateArray());
    JsonElement valid = Assert.Single(branch.GetProperty("nodes").EnumerateArray());
    Assert.Equal("decision", valid.GetProperty("kind").GetString());
    Assert.Equal("order.IsValid", valid.GetProperty("text").GetString());
    Assert.Equal("0", valid.GetProperty("step").GetString());
    JsonElement validBranch = valid.GetProperty("branches")[0];
    Assert.Equal("order.IsValid", validBranch.GetProperty("label").GetString());
    JsonElement save = Assert.Single(validBranch.GetProperty("nodes").EnumerateArray());
    Assert.Equal("member-use", save.GetProperty("kind").GetString());
    Assert.Equal(SaveText, save.GetProperty("uses").GetString());
    Assert.Equal("box-0", save.GetProperty("classBox").GetString());
    Assert.Equal(new[] { "new" }, save.GetProperty("planStatus").EnumerateArray().Select(status => status.GetString()));
    JsonElement classBox = Assert.Single(answer.Result.GetProperty("classBoxes").EnumerateArray());
    Assert.Equal("box-0", classBox.GetProperty("id").GetString());
    Assert.Equal("Orders API › Shop.Store", classBox.GetProperty("label").GetString());
  }

  [Fact]
  public async Task Show_Member_LeavesEachUsedMembersOwnFlowClosed()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.ScriptMethodFlow(Place, PlaceFlow());
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("flow", "show", PlaceText);

    // Then
    MethodFlowRequest request = Assert.Single(openSystem.MethodFlowRequests);
    Assert.False(request.OpensUsedMembers);
    Assert.Empty(request.Opened);
    Assert.Empty(request.Collapsed);
  }

  [Fact]
  public async Task Show_Text_PrintsAnIndentedTree()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.ScriptMethodFlow(Place, PlaceFlow());
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "show", PlaceText, "--text");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    List<string> lines = answer.Output.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
    string validLine = lines.First(line => line.TrimStart(' ', '-') == "path: 0.0.0");
    string saveLine = lines.First(line => line.TrimStart(' ', '-') == "path: 0.0.0.0.0");
    Assert.True(IndentOf(saveLine) > IndentOf(validLine), "The member use isn't indented under the decision.");
    Assert.Contains(lines, line => line.Trim() == "kind: decision");
  }

  [Fact]
  public async Task Show_NoFlow_IsARuleError()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "show", PlaceText);

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task FlowShow_DiffsOnlyUnderAPlan_PrintsOnlyKeptNodesWithHasLeftOutNeighbours()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    openSystem.ScriptMethodFlow(Place, PlaceFlow());
    openSystem.OutsideDiffsFlowPaths.Add("0.0.0.0.0");
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "show", PlaceText, "--diffs-only", "--plan", "add-payments");

    // Then
    Assert.True(Assert.Single(openSystem.MethodFlowRequests).DiffsOnly);
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement root = answer.Result.GetProperty("root");
    Assert.False(root.GetProperty("hasLeftOutNeighbors").GetBoolean());
    JsonElement valid = Assert.Single(root.GetProperty("branches")[0].GetProperty("nodes").EnumerateArray());
    Assert.True(valid.GetProperty("hasLeftOutNeighbors").GetBoolean());
    Assert.Empty(valid.GetProperty("branches")[0].GetProperty("nodes").EnumerateArray());
  }

  [Fact]
  public async Task FlowShow_DiffsOnlyWithNoPlan_AnswersARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.ScriptMethodFlow(Place, PlaceFlow());
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "show", PlaceText, "--diffs-only");

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task Add_UnderAPlan_SendsTheDraft()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run(
      "flow", "add", PlaceText, "--kind", "member-use", "--uses", SaveText, "--parent", "0", "--branch", "1", "--after", "0.0",
      "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.AddFlowStep), write.Method);
    Assert.Equal(new FlowStepDraft(Place, FlowNodeKind.MemberUse, Save, null, null, new FlowPlace("0", 1, "0.0")), write.Arguments[0]);
  }

  [Fact]
  public async Task Edit_SendsTheStepAndDraft()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    openSystem.ScriptMethodFlow(Place, PlaceFlow());
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "edit", PlaceText, "0", "--step-text", "order.IsPaid", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.EditFlowStep), write.Method);
    Assert.Equal(new FlowStepRef(Place, "0"), write.Arguments[0]);
    Assert.Equal(new FlowStepDraft(Place, FlowNodeKind.Decision, null, "order.IsPaid", null, new FlowPlace(null, 0, null)), write.Arguments[1]);
  }

  [Fact]
  public async Task Edit_InterfaceUseDrawnAsADecision_ChangesWhatItUses()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    FlowNodeDto notify = new FlowNodeDto("0.0.0", "member:notify", FlowNodeKind.Decision, "Send()", null, Save, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, new FlowStepRef(Place, "0"), FlowNodeKind.MemberUse);
    FlowNodeDto root = new FlowNodeDto("0", "member:place", FlowNodeKind.Method, "Place()", null, Place, null, new[] { new FlowBranchDto(null, new[] { notify }) }, null, false, true, null, null, null);
    openSystem.ScriptMethodFlow(Place, new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>()));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "edit", PlaceText, "0", "--uses", PlaceText, "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new FlowStepDraft(Place, FlowNodeKind.MemberUse, Place, null, null, new FlowPlace(null, 0, null)), write.Arguments[1]);
  }

  [Fact]
  public async Task Move_SendsThePlace()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "move", PlaceText, "0.0", "--after", "0", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.MoveFlowStep), write.Method);
    Assert.Equal(new object?[] { new FlowStepRef(Place, "0.0"), new FlowPlace(null, 0, "0") }, write.Arguments);
  }

  [Fact]
  public async Task Remove_SendsTheStep()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "remove", PlaceText, "0", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RemoveFlowStep), write.Method);
    Assert.Equal(new object?[] { new FlowStepRef(Place, "0") }, write.Arguments);
  }

  [Fact]
  public async Task Revert_SendsTheFlowStepRef()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "revert", PlaceText, "0", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForFlowStep(Place, "0") }, write.Arguments);
  }

  [Fact]
  public async Task Add_NoPlan_IsARuleError()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("flow", "add", PlaceText, "--kind", "decision", "--step-text", "order.IsPaid");

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
    Assert.Empty(openSystem.PlanWrites);
  }

  private static int IndentOf(string line) => line.Length - line.TrimStart(' ', '-').Length;

  // Place() decides whether the order is valid, and saves it to the store if it is; the plan adds the save.
  private static MethodFlowDto PlaceFlow()
  {
    PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
    FlowNodeDto save = new FlowNodeDto("0.0.0.0.0", "member:save", FlowNodeKind.MemberUse, "Save()", null, Save, "box-0", Array.Empty<FlowBranchDto>(), null, false, false, null, isNew, new FlowStepRef(Place, "0.0"));
    FlowBranchDto validBranch = new FlowBranchDto("order.IsValid", new[] { save });
    FlowNodeDto valid = new FlowNodeDto("0.0.0", "step:valid", FlowNodeKind.Decision, "order.IsValid", "order.IsValid", null, null, new[] { validBranch }, null, false, true, null, null, new FlowStepRef(Place, "0"));
    FlowNodeDto root = new FlowNodeDto("0", "member:place", FlowNodeKind.Method, "Place()", null, Place, null, new[] { new FlowBranchDto(null, new[] { valid }) }, null, false, true, null, null, null);
    FlowClassBoxDto store = new FlowClassBoxDto("box-0", "Orders API › Shop.Store", Store, "type:store", null);
    return new MethodFlowDto(root, new[] { store }, Array.Empty<CodeCrumbDto>());
  }
}
