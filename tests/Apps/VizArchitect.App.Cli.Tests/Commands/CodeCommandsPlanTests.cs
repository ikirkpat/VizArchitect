using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class CodeCommandsPlanTests
{
  private const string DataText = "build-unit:core/data";
  private const string CartText = "node:build-unit:core/data#T:Shop.Cart";
  private const string SalesText = "node:build-unit:core/data#N:Shop.Sales";
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly CodeOwnerRef Data = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.DataId);
  private static readonly CodeKey CartKey = CodeKey.Parse("T:Shop.Cart");
  private static readonly CodeKey BasketKey = CodeKey.Parse("T:Shop.Basket");
  private static readonly CodeKey SalesKey = CodeKey.Parse("N:Shop.Sales");
  private static readonly CodeBoxRef Cart = CodeBoxRef.ForNode(Data, CartKey);

  private static readonly PlanningHelpDto TypeHelp = new PlanningHelpDto(new[]
  {
    new PlanningKindDto(
      CodeNodeKind.Type,
      new[] { "«class»", "«interface»" },
      new[] { new PlanningDetailDto("baseTypes", "Base types", true) }),
    new PlanningKindDto(
      CodeNodeKind.Member,
      new[] { "«method»" },
      new[] { new PlanningDetailDto("returnType", "Return type", false), new PlanningDetailDto("parameters", "Parameters", true) }),
  });

  [Fact]
  public async Task Kinds_ListsTheHelp()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.PlanningHelp = TypeHelp;
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "kinds", DataText);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { Data }, openSystem.PlanningHelpRequests);
    JsonElement type = answer.Result.GetProperty("kinds")[0];
    Assert.Equal("type", type.GetProperty("kind").GetString());
    Assert.Equal(new[] { "«class»", "«interface»" }, type.GetProperty("labels").EnumerateArray().Select(label => label.GetString()));
    JsonElement detail = Assert.Single(type.GetProperty("details").EnumerateArray());
    Assert.Equal("baseTypes", detail.GetProperty("name").GetString());
    Assert.Equal("Base types", detail.GetProperty("label").GetString());
    Assert.True(detail.GetProperty("isList").GetBoolean());
  }

  [Fact]
  public async Task Add_UnderAPlan_AddsTheNode()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    openSystem.ScriptCodeMap(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Data)), MapOf(BoxOf(Cart, "Cart")));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "add", DataText, "Cart", "--kind", "class", "--description", "Holds items", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.AddCodeNode), write.Method);
    Assert.Equal(Data, write.Arguments[0]);
    Assert.Null(write.Arguments[1]);
    Assert.Equal(CodeNodeKind.Type, write.Arguments[2]);
    Assert.Equal("«class»", write.Arguments[3]);
    Assert.Equal("Cart", write.Arguments[4]);
    Assert.Equal("Holds items", write.Arguments[5]);
    Assert.Empty((IReadOnlyDictionary<string, string>)write.Arguments[6]!);
    Assert.Equal(CartText, answer.Result.GetProperty("box").GetProperty("key").GetString());
  }

  [Fact]
  public async Task Add_WithNoPlan_FailsAsRule()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.PlanningHelp = TypeHelp;
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "add", DataText, "Cart", "--kind", "«class»");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
    Assert.Empty(openSystem.PlanWrites);
  }

  [Fact]
  public async Task Edit_Move_Remove_UnderAPlan_ChangeIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CodeScopeRef dataLevel = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Data));
    CodeBoxDto cart = BoxOf(Cart, "Cart") with { Description = "Holds items", Details = new Dictionary<string, string> { ["baseTypes"] = "Entity" } };
    CodeBoxDto basket = BoxOf(CodeBoxRef.ForNode(Data, BasketKey), "Basket");
    openSystem.ScriptCodeMap(dataLevel, MapOf(cart, basket));
    openSystem.ScriptCodeMap(CodeScopeRef.ForBox(Cart), PathTo(dataLevel, CodeScopeRef.ForBox(Cart)));
    openSystem.ScriptCodeMap(CodeScopeRef.ForBox(CodeBoxRef.ForNode(Data, SalesKey)), MapOf(cart));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer edited = await run.Run("code", "edit", CartText, "--name", "Basket", "--plan", "add-payments");
    CliAnswer moved = await run.Run("code", "move", CartText, "--parent", SalesText, "--plan", "add-payments");
    CliAnswer removed = await run.Run("code", "remove", CartText, "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, edited.ExitCode);
    Assert.Equal(AnswerWriter.OkExitCode, moved.ExitCode);
    Assert.Equal(AnswerWriter.OkExitCode, removed.ExitCode);
    Assert.Equal(
      new[] { nameof(IOpenSystem.EditCodeNode), nameof(IOpenSystem.MoveCodeNode), nameof(IOpenSystem.RemoveCodeNode) },
      openSystem.PlanWrites.Select(write => write.Method));
    IReadOnlyList<object?> edit = openSystem.PlanWrites[0].Arguments;
    Assert.Equal(new object?[] { Cart, "«class»", "Basket", "Holds items" }, edit.Take(4));
    Assert.Equal("Entity", ((IReadOnlyDictionary<string, string>)edit[4]!)["baseTypes"]);
    CodeBoxRef sales = CodeBoxRef.ForNode(Data, SalesKey);
    Assert.Equal(new object?[] { Cart, sales, false }, openSystem.PlanWrites[1].Arguments);
    Assert.Equal(new object?[] { Cart }, openSystem.PlanWrites[2].Arguments);
    Assert.Equal("node:build-unit:core/data#T:Shop.Basket", edited.Result.GetProperty("box").GetProperty("key").GetString());
    Assert.Equal(CartText, moved.Result.GetProperty("box").GetProperty("key").GetString());
  }

  [Fact]
  public async Task Add_DetailOption_ParsesNameEqualsValue()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CodeBoxDto total = BoxOf(CodeBoxRef.ForNode(Data, CodeKey.Parse("M:Shop.Cart.Total")), "Total") with { KindLabel = "«method»" };
    openSystem.ScriptCodeMap(CodeScopeRef.ForBox(Cart), MapOf(total));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run(
      "code", "add", DataText, "Total", "--kind", "method", "--parent", CartText,
      "--detail", "returnType=decimal", "--detail", "parameters=int count", "--detail", "parameters=string code=x",
      "--plan", "add-payments");

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(CartKey, write.Arguments[1]);
    Assert.Equal(CodeNodeKind.Member, write.Arguments[2]);
    IReadOnlyDictionary<string, string> details = (IReadOnlyDictionary<string, string>)write.Arguments[6]!;
    Assert.Equal("decimal", details["returnType"]);
    Assert.Equal("int count\nstring code=x", details["parameters"]);
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
  }

  [Fact]
  public async Task Add_DetailWithoutEquals_IsAUsageError()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "add", DataText, "Total", "--kind", "method", "--detail", "decimal", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Empty(openSystem.PlanWrites);
  }

  [Fact]
  public async Task Revert_UnderAPlan_RevertsTheNode()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CodeScopeRef dataLevel = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Data));
    openSystem.ScriptCodeMap(dataLevel, MapOf(BoxOf(Cart, "Cart")));
    openSystem.ScriptCodeMap(CodeScopeRef.ForBox(Cart), PathTo(dataLevel, CodeScopeRef.ForBox(Cart)));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "revert", "node:build-unit:core/data#T:Shop.Cart", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForBox(ItemKind.Type, Cart) }, write.Arguments);
  }

  [Fact]
  public async Task CodeMove_ParentInAnotherBuildUnit_SendsThatBox()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId);
    CodeBoxRef apiSales = CodeBoxRef.ForNode(api, SalesKey);
    openSystem.ScriptCodeMap(CodeScopeRef.ForBox(apiSales), MapOf(BoxOf(CodeBoxRef.ForNode(api, CartKey), "Cart")));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "move", CartText, "--parent", "node:build-unit:core/api#N:Shop.Sales", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { Cart, apiSales, false }, write.Arguments);
    Assert.Equal("node:build-unit:core/api#T:Shop.Cart", answer.Result.GetProperty("box").GetProperty("key").GetString());
  }

  [Fact]
  public async Task Move_IntoAParentInARegion_ReportsDroppedPlacements()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    openSystem.PlacementsDropped = new[] { new PlacementDto(Cart, "Cart", "«class»", ItemId.Parse("domain"), "Domain", true) };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "move", CartText, "--parent", "build-unit:core/api", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement dropped = Assert.Single(answer.Result.GetProperty("droppedPlacements").EnumerateArray());
    Assert.Equal(CartText, dropped.GetProperty("box").GetString());
    Assert.Equal("domain", dropped.GetProperty("region").GetString());
  }

  [Theory]
  [InlineData("build-unit:core/api")]
  [InlineData("package:serilog@3.1.0")]
  public async Task CodeMove_ParentABuildUnitOrPackage_MeansItsTop(string parentText)
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "move", CartText, "--parent", parentText, "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    CodeBoxRef parent = (CodeBoxRef)write.Arguments[1]!;
    Assert.Null(parent.Key);
    Assert.Equal(parentText.StartsWith("package:", StringComparison.Ordinal) ? CodeOwnerRef.ForPackage("serilog@3.1.0") : CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId), parent.Owner);
  }

  [Fact]
  public async Task CodeMove_ParentAComponent_IsAUsageFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "move", CartText, "--parent", "component:core", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
    Assert.Empty(openSystem.PlanWrites);
  }

  [Fact]
  public async Task CodeMove_RemoveUnusedLinks_IsPassedOn()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "move", CartText, "--parent", "build-unit:core/api", "--remove-unused-links", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(true, write.Arguments[2]);
  }

  [Fact]
  public async Task CodeMove_ALoopRefusal_IsARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    openSystem.FailNextWith("This would make a loop: Data → API → Data.");
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "move", CartText, "--parent", "build-unit:core/api", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
    Assert.Equal("This would make a loop: Data → API → Data.", answer.Error.GetProperty("message").GetString());
  }

  private static FakeOpenSystem PlannedSystemIn(FakeSystemSessions sessions)
  {
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
    openSystem.PlanningHelp = TypeHelp;
    return openSystem;
  }

  private static CodeBoxDto BoxOf(CodeBoxRef box, string name)
  {
    return new CodeBoxDto(box, name, "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  private static CodeMapDto MapOf(params CodeBoxDto[] boxes)
  {
    return new CodeMapDto(boxes, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
  }

  private static CodeMapDto PathTo(CodeScopeRef parentLevel, CodeScopeRef level)
  {
    CodeCrumbDto[] path = { new CodeCrumbDto("data", parentLevel), new CodeCrumbDto("Cart", level) };
    return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), path);
  }
}
