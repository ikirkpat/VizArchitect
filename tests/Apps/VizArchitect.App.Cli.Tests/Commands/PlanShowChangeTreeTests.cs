using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class PlanShowChangeTreeTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly CodeOwnerRef Data = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.DataId);
  private static readonly CodeBoxRef Cart = CodeBoxRef.ForNode(Data, CodeKey.Parse("T:Shop.Cart"));

  [Fact]
  public async Task Show_PrintsTheChangeTreeWithRefs()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
    openSystem.PlanChanges = new[] { SystemChange() };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "show", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("add-payments", answer.Result.GetProperty("id").GetString());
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
  public async Task Show_ListsGroupAndMembershipChanges()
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
    CliAnswer answer = await run.Run("plan", "show", "add-payments");

    // Then
    JsonElement group = Assert.Single(answer.Result.GetProperty("changes").EnumerateArray());
    Assert.Equal("package-group:logging", group.GetProperty("item").GetString());
    Assert.Equal("package-in-group:NLog", group.GetProperty("children")[0].GetProperty("item").GetString());
  }

  [Fact]
  public async Task Show_ListsRegionsAndNodesInThem()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    PlanChangeDto core = Change(PlanItemRef.ForRegionPlacement(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(SampleSystem.CoreId))), "Core", "«component»", PlanStatus.New, null);
    PlanChangeDto cart = Change(PlanItemRef.ForRegionPlacement(Cart), "Cart", "«class»", PlanStatus.New, null);
    PlanChangeDto domain = Change(PlanItemRef.ForRegion(ItemId.Parse("domain")), "Domain", "«region»", PlanStatus.Modified, null, core, cart);
    openSystem.PlanChanges = new[] { domain };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "show", "add-payments");

    // Then
    JsonElement region = Assert.Single(answer.Result.GetProperty("changes").EnumerateArray());
    Assert.Equal("region:domain", region.GetProperty("item").GetString());
    Assert.Equal(
      new[] { "node-in-region:component:core", "node-in-region:node:build-unit:core/data#T:Shop.Cart" },
      region.GetProperty("children").EnumerateArray().Select(node => node.GetProperty("item").GetString()));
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
    CliAnswer answer = await run.Run("plan", "show", "add-payments");

    // Then
    JsonElement change = Assert.Single(answer.Result.GetProperty("changes").EnumerateArray());
    Assert.Equal("This already exists in the code.", change.GetProperty("planProblem").GetString());
  }

  [Fact]
  public async Task Output_HasNoOwnChangeField()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
    PlanChangeDto orders = new PlanChangeDto(PlanItemRef.ForComponent(ItemId.Parse("orders")), "Orders", "«component»", isNew, null, null, null, Array.Empty<PlanChangeDto>(), null, true);
    openSystem.PlanChanges = new[] { orders };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("plan", "show", "add-payments");

    // Then
    JsonElement change = Assert.Single(answer.Result.GetProperty("changes").EnumerateArray());
    Assert.False(change.TryGetProperty("isOwnChange", out _));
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
