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
