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

  [Fact]
  public async Task MapShow_WithGroupingFolder_ShowsFolders()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("map", "show", "--scope", "build-unit:core/api", "--grouping", "folder");

    // Then
    CodeMapRequest request = Assert.Single(openSystem.CodeMapRequests);
    Assert.Equal(CodeGrouping.Folder, request.Grouping);
  }

  [Fact]
  public async Task MapShow_WithoutGrouping_UsesStartingGrouping()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithGrouping(CodeGrouping.Folder);
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("map", "show", "--scope", "build-unit:core/api");

    // Then
    CodeMapRequest request = Assert.Single(openSystem.CodeMapRequests);
    Assert.Equal(CodeGrouping.Folder, request.Grouping);
  }

  [Fact]
  public async Task MapShow_DiffsOnlyUnderAPlan_PrintsOnlyKeptBoxesWithHasLeftOutNeighbours()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CodeBoxRef shipping = ScriptOrdersBillingAndShipping(openSystem);
    openSystem.OutsideDiffs.Add(shipping);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("map", "show", "--scope", "build-unit:core/api", "--diffs-only", "--plan", "add-payments");

    // Then
    Assert.True(Assert.Single(openSystem.CodeMapRequests).DiffsOnly);
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    List<JsonElement> boxes = answer.Result.GetProperty("boxes").EnumerateArray().ToList();
    Assert.Equal(new[] { "Orders", "Billing" }, boxes.Select(box => box.GetProperty("name").GetString()));
    Assert.False(boxes[0].GetProperty("hasLeftOutNeighbors").GetBoolean());
    Assert.True(boxes[1].GetProperty("hasLeftOutNeighbors").GetBoolean());
    JsonElement line = Assert.Single(answer.Result.GetProperty("lines").EnumerateArray());
    Assert.Equal("node:build-unit:core/api#N:Shop.Billing", line.GetProperty("to").GetString());
  }

  [Fact]
  public async Task MapShow_WithoutDiffsOnly_LeavesHasLeftOutNeighboursOut()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CodeBoxRef shipping = ScriptOrdersBillingAndShipping(openSystem);
    openSystem.OutsideDiffs.Add(shipping);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("map", "show", "--scope", "build-unit:core/api", "--plan", "add-payments");

    // Then
    List<JsonElement> boxes = answer.Result.GetProperty("boxes").EnumerateArray().ToList();
    Assert.Equal(3, boxes.Count);
    Assert.All(boxes, box => Assert.False(box.TryGetProperty("hasLeftOutNeighbors", out _)));
  }

  [Fact]
  public async Task MapShow_DiffsOnlyWithNoPlan_AnswersARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    ScriptOrdersBillingAndShipping(openSystem);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("map", "show", "--scope", "build-unit:core/api", "--diffs-only");

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task MapShow_BoxWithASpot_PrintsCodeWithFilePathAndLine()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CodeSpotDto spot = new CodeSpotDto("/code/shop/src/Order.cs", CodePath.Parse("src/Order.cs"), 12, null);
    CodeScopeRef scope = ScriptOneTypeBox(openSystem, spot);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("map", "show", "--scope", "build-unit:core/api");

    // Then
    JsonElement code = Assert.Single(answer.Result.GetProperty("boxes").EnumerateArray()).GetProperty("code");
    Assert.Equal("/code/shop/src/Order.cs", code.GetProperty("file").GetString());
    Assert.Equal("src/Order.cs", code.GetProperty("path").GetString());
    Assert.Equal(12, code.GetProperty("line").GetInt32());
    Assert.False(code.TryGetProperty("problem", out _));
  }

  [Fact]
  public async Task MapShow_BoxWithAProblem_PrintsOnlyTheProblem()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CodeSpotDto spot = new CodeSpotDto(null, null, null, "Refresh first.");
    ScriptOneTypeBox(openSystem, spot);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("map", "show", "--scope", "build-unit:core/api");

    // Then
    JsonElement code = Assert.Single(answer.Result.GetProperty("boxes").EnumerateArray()).GetProperty("code");
    Assert.Equal("Refresh first.", code.GetProperty("problem").GetString());
    Assert.Equal(new[] { "problem" }, code.EnumerateObject().Select(property => property.Name));
  }

  [Fact]
  public async Task MapShow_BoxWithNoSpot_LeavesCodeOut()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    ScriptOneTypeBox(openSystem, null);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("map", "show", "--scope", "build-unit:core/api");

    // Then
    JsonElement box = Assert.Single(answer.Result.GetProperty("boxes").EnumerateArray());
    Assert.False(box.TryGetProperty("code", out _));
  }

  [Fact]
  public async Task MapShow_PrintsAGroupBoxWithAPackageGroupRef()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId);
    CodeScopeRef scope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef logging = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(ItemId.Parse("logging")));
    CodeBoxDto groupBox = new CodeBoxDto(logging, "Logging", "«package group»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(scope, new CodeMapDto(new[] { groupBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("map", "show", "--scope", "build-unit:core/api");

    // Then
    JsonElement box = Assert.Single(answer.Result.GetProperty("boxes").EnumerateArray());
    Assert.Equal("package-group:logging", box.GetProperty("key").GetString());
    Assert.Equal("external", box.GetProperty("ownership").GetString());
  }

  // Scripts the API level with three namespaces joined Orders → Billing → Shipping; gives back Shipping.
  private static CodeBoxRef ScriptOrdersBillingAndShipping(FakeOpenSystem openSystem)
  {
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId);
    CodeScopeRef scope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef orders = CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop.Orders"));
    CodeBoxRef billing = CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop.Billing"));
    CodeBoxRef shipping = CodeBoxRef.ForNode(api, CodeKey.Parse("N:Shop.Shipping"));
    CodeBoxDto ordersBox = new CodeBoxDto(orders, "Orders", "namespace", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto billingBox = new CodeBoxDto(billing, "Billing", "namespace", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto shippingBox = new CodeBoxDto(shipping, "Shipping", "namespace", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeLineDto ordersToBilling = new CodeLineDto(orders, billing, "references", 1, null);
    CodeLineDto billingToShipping = new CodeLineDto(billing, shipping, "references", 1, null);
    CodeMapDto map = new CodeMapDto(new[] { ordersBox, billingBox, shippingBox }, new[] { ordersToBilling, billingToShipping }, Array.Empty<CodeCrumbDto>());
    openSystem.ScriptCodeMap(scope, map);
    return shipping;
  }

  private static CodeScopeRef ScriptOneTypeBox(FakeOpenSystem openSystem, CodeSpotDto? spot)
  {
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId);
    CodeScopeRef scope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef order = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Order"));

    CodeBoxDto orderBox = new CodeBoxDto(
      order,
      "Order",
      "class",
      CodeNodeKind.Type,
      CodeOwnership.Viewed,
      true,
      false,
      false,
      Array.Empty<CodeBoxDto>(),
      null,
      null,
      false,
      Spot: spot);

    openSystem.ScriptCodeMap(scope, new CodeMapDto(new[] { orderBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    return scope;
  }
}
