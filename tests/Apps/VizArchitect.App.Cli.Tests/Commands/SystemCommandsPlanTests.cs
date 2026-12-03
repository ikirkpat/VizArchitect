using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class SystemCommandsPlanTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly CodeOwnerRef Data = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.DataId);
  private static readonly CodeBoxRef Cart = CodeBoxRef.ForNode(Data, CodeKey.Parse("T:Shop.Cart"));

  [Fact]
  public async Task Edit_StartPlan_StartsItAndAnswersWithPlan()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "edit", "--start-plan", "add-payments", "--plan-title", "Add payments", "--plan-link", "https://tickets.example/PAY-1");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.StartPlan), nameof(IOpenSystem.Save) }, openSystem.Calls);
    PlanDto plan = Assert.Single(openSystem.Plans);
    Assert.Equal(new[] { "https://tickets.example/PAY-1" }, plan.Links);
    Assert.Equal("add-payments", answer.Json.GetProperty("planId").GetString());
    JsonElement planOutput = answer.Result.GetProperty("plan");
    Assert.Equal("add-payments", planOutput.GetProperty("id").GetString());
    Assert.Equal("Add payments", planOutput.GetProperty("title").GetString());
  }

  [Fact]
  public async Task Edit_PlanTitleAndLinks_EditsTheOpenPlan()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", "Cards", new[] { "old" }, StartedAt, StartedAt));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "edit", "--plan", "add-payments", "--plan-title", "Card payments", "--plan-link", "a", "--plan-link", "b");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanDto plan = Assert.Single(openSystem.Plans);
    Assert.Equal(PlanId, plan.Id);
    Assert.Equal("Card payments", plan.Title);
    Assert.Equal("Cards", plan.Description);
    Assert.Equal(new[] { "a", "b" }, plan.Links);
  }

  [Fact]
  public async Task Edit_PlanNewId_RenamesIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, new[] { "old" }, StartedAt, StartedAt));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "edit", "--plan", "add-payments", "--plan-new-id", "card-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanDto plan = Assert.Single(openSystem.Plans);
    Assert.Equal(ItemId.Parse("card-payments"), plan.Id);
    Assert.Equal("Add payments", plan.Title);
    Assert.Equal(new[] { "old" }, plan.Links);
  }

  [Fact]
  public async Task Edit_DeletePlan_DeletesIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "edit", "--plan", "add-payments", "--delete-plan");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Empty(openSystem.Plans);
    Assert.Contains(nameof(IOpenSystem.DeletePlan), openSystem.Calls);
  }

  [Fact]
  public async Task Edit_StartPlanWithPlanOption_IsAUsageError()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "edit", "--start-plan", "add-payments", "--plan-title", "Add payments", "--plan", "other");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
    Assert.Empty(openSystem.Plans);
  }

  [Fact]
  public async Task Edit_StartPlan_IgnoresVizarchitectPlan()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);
    run.SetEnvironment(PlanChoice.EnvironmentVariable, "other");

    // When
    CliAnswer answer = await run.Run("system", "edit", "--start-plan", "add-payments", "--plan-title", "Add payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Single(openSystem.Plans);
  }

  [Fact]
  public async Task PlanWithNoPlan_IsAUsageError()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show", "--plan", "add-payments", "--no-plan");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
  }

  [Fact]
  public async Task Edit_DeletePlanWithOtherPlanOptions_IsAUsageError()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "edit", "--plan", "add-payments", "--delete-plan", "--plan-title", "Other");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
    Assert.Single(openSystem.Plans);
  }

  [Fact]
  public async Task Show_ListsPlansIdAndTitle()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(
      new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt),
      new PlanDto(ItemId.Parse("split-orders"), "Split orders", null, Array.Empty<string>(), StartedAt, StartedAt));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement[] plans = answer.Result.GetProperty("plans").EnumerateArray().ToArray();
    Assert.Equal(2, plans.Length);
    Assert.Equal("add-payments", plans[0].GetProperty("id").GetString());
    Assert.Equal("Add payments", plans[0].GetProperty("title").GetString());
    Assert.Equal("split-orders", plans[1].GetProperty("id").GetString());
  }

  [Fact]
  public async Task Show_UnderAPlan_PrintsPlanAndTheChangeTreeWithRefs()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt));
    openSystem.PlanChanges = new[] { SystemChange() };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("add-payments", answer.Result.GetProperty("plan").GetProperty("id").GetString());
    JsonElement system = Assert.Single(answer.Result.GetProperty("changes").EnumerateArray());
    Assert.Equal("system", system.GetProperty("item").GetString());
    Assert.Equal("«system»", system.GetProperty("kind").GetString());
    Assert.Equal(new[] { "modified" }, system.GetProperty("planStatus").EnumerateArray().Select(status => status.GetString()));
    Assert.False(system.TryGetProperty("level", out _));
    JsonElement[] children = system.GetProperty("children").EnumerateArray().ToArray();
    JsonElement core = children[0];
    Assert.Equal("component:core", core.GetProperty("item").GetString());
    Assert.Equal("renamed from Main", core.GetProperty("what").GetString());
    JsonElement cart = core.GetProperty("children")[0].GetProperty("children")[0];
    Assert.Equal("node:build-unit:core/data#T:Shop.Cart", cart.GetProperty("item").GetString());
    Assert.Equal("build-unit:core/data", cart.GetProperty("level").GetString());
    Assert.Equal("This already exists in the code.", cart.GetProperty("planProblem").GetString());
    JsonElement link = children[1];
    Assert.Equal("link:system->external-system:payments", link.GetProperty("item").GetString());
    Assert.Equal("Shop → Payments", link.GetProperty("name").GetString());
  }

  [Fact]
  public async Task SystemShow_ListsGroupAndMembershipChanges()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
    PlanChangeDto nlog = new PlanChangeDto(PlanItemRef.ForPackageMembership("NLog"), "NLog", "«external package»", isNew, null, null, null, Array.Empty<PlanChangeDto>());
    PlanChangeDto logging = new PlanChangeDto(PlanItemRef.ForPackageGroup(ItemId.Parse("logging")), "Logging", "«package group»", isNew, null, null, null, new[] { nlog });
    openSystem.PlanChanges = new[] { logging };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show", "--plan", "add-payments");

    // Then
    JsonElement group = Assert.Single(answer.Result.GetProperty("changes").EnumerateArray());
    Assert.Equal("package-group:logging", group.GetProperty("item").GetString());
    Assert.Equal("package-in-group:NLog", group.GetProperty("children")[0].GetProperty("item").GetString());
  }

  [Fact]
  public async Task Show_AFlaggedChange_HasPlanProblem()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    PlanStatusDto flagged = new PlanStatusDto(new[] { PlanStatus.New }, "This already exists in the code.");
    PlanChangeDto orders = new PlanChangeDto(PlanItemRef.ForComponent(ItemId.Parse("orders")), "Orders", "«component»", flagged, null, null, null, Array.Empty<PlanChangeDto>());
    openSystem.PlanChanges = new[] { orders };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show", "--plan", "add-payments");

    // Then
    JsonElement change = Assert.Single(answer.Result.GetProperty("changes").EnumerateArray());
    Assert.Equal("This already exists in the code.", change.GetProperty("planProblem").GetString());
  }

  [Fact]
  public async Task Show_WithNoPlan_PrintsNoChanges()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.PlanChanges = new[] { SystemChange() };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show", "--no-plan");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.False(answer.Result.TryGetProperty("plan", out _));
    Assert.False(answer.Result.TryGetProperty("changes", out _));
  }

  [Fact]
  public async Task Revert_RevertsTheSystemsChanges()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "revert", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForSystem(ShopId) }, write.Arguments);
  }

  private static PlanChangeDto SystemChange()
  {
    PlanChangeDto cart = new PlanChangeDto(
      PlanItemRef.ForBox(ItemKind.Type, Cart),
      "Cart",
      "«class»",
      new PlanStatusDto(new[] { PlanStatus.New }, "This already exists in the code."),
      null,
      CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Data)),
      Cart,
      Array.Empty<PlanChangeDto>());
    PlanChangeDto data = Change(PlanItemRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.DataId), "Data", "«build unit»", PlanStatus.Unchanged, null, cart);
    PlanChangeDto core = Change(PlanItemRef.ForComponent(SampleSystem.CoreId), "Core", "«component»", PlanStatus.Renamed, "renamed from Main", data);
    IntegrationRef shopCallsPayments = new IntegrationRef(
      LinkEndRef.ForSystem(ShopId),
      ItemId.Parse("system-dependency"),
      LinkEndRef.ForExternalSystem(SampleSystem.PaymentsId),
      ItemId.Parse("system-dependency-target"),
      ItemId.Parse("calls-out-to"));
    PlanChangeDto link = Change(PlanItemRef.ForLink(shopCallsPayments), "Shop → Payments", "«link»", PlanStatus.New, null);
    return Change(PlanItemRef.ForSystem(ShopId), "Shop", "«system»", PlanStatus.Modified, null, core, link);
  }

  private static PlanChangeDto Change(PlanItemRef item, string name, string kind, PlanStatus status, string? what, params PlanChangeDto[] children)
  {
    PlanStatusDto planStatus = new PlanStatusDto(new[] { status }, null);
    return new PlanChangeDto(item, name, kind, planStatus, what, null, null, children);
  }
}
