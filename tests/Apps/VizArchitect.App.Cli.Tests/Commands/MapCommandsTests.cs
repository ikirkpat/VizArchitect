using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class MapCommandsTests
{
  [Fact]
  public async Task Show_AsksForTheScopeWithTheBoxesToOpen_AndPrintsBoxesLinesAndBreakdowns()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId);
    CodeScopeRef scope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef orders = CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop.Orders"));
    CodeBoxRef billing = CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop.Billing"));
    CodeBoxDto ordersBox = new CodeBoxDto(orders, "Orders", "namespace", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, true, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto billingBox = new CodeBoxDto(billing, "Billing", "namespace", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    PatternCountDto calls = new PatternCountDto("calls", 3);
    PatternCountDto references = new PatternCountDto("references", 3, new[] { calls });
    CodeLineDto line = new CodeLineDto(orders, billing, "references", 3, null, Breakdown: new[] { references }, IsRollUp: true);
    CodeCrumbDto crumb = new CodeCrumbDto("API", scope);
    openSystem.ScriptCodeMap(scope, new CodeMapDto(new[] { ordersBox, billingBox }, new[] { line }, new[] { crumb }));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("map", "show", "--scope", "build-unit:core/api", "--open", "node:build-unit:core/api#N:Shop.Orders");

    // Then
    CodeMapRequest request = Assert.Single(openSystem.CodeMapRequests);
    Assert.Equal(scope, request.Scope);
    Assert.Equal(new[] { orders }, request.Expanded);
    Assert.False(request.ShowsExternalPackages);
    Assert.False(request.ShowsPlatformLibraries);
    Assert.True(request.ShowsOtherBuildUnits);

    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("build-unit:core/api", answer.Result.GetProperty("scope").GetString());
    List<JsonElement> boxes = answer.Result.GetProperty("boxes").EnumerateArray().ToList();
    Assert.Equal("node:build-unit:core/api#N:Shop.Orders", boxes[0].GetProperty("key").GetString());
    Assert.Equal("namespace", boxes[0].GetProperty("kind").GetString());
    Assert.True(boxes[0].GetProperty("isOpen").GetBoolean());
    JsonElement printedLine = Assert.Single(answer.Result.GetProperty("lines").EnumerateArray());
    Assert.Equal("node:build-unit:core/api#N:Shop.Billing", printedLine.GetProperty("to").GetString());
    Assert.Equal(3, printedLine.GetProperty("count").GetInt32());
    Assert.True(printedLine.GetProperty("isRollUp").GetBoolean());
    JsonElement breakdown = Assert.Single(printedLine.GetProperty("breakdown").EnumerateArray());
    Assert.Equal("references", breakdown.GetProperty("pattern").GetString());
    Assert.Equal("calls", Assert.Single(breakdown.GetProperty("below").EnumerateArray()).GetProperty("pattern").GetString());
  }
}
