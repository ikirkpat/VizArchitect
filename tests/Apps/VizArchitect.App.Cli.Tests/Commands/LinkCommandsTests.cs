using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class LinkCommandsTests
{
  [Fact]
  public async Task List_WithScope_PrintsTheLinksTouchingIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    IntegrationRef apiToData = SampleSystem.ApiToData();
    IntegrationRef shopToPayments = new IntegrationRef(
      LinkEndRef.ForSystem(ItemId.Parse("shop")),
      ItemId.Parse("system-dependency"),
      LinkEndRef.ForExternalSystem(SampleSystem.PaymentsId),
      ItemId.Parse("system-dependency-target"),
      ItemId.Parse("calls-out-to"));

    openSystem.StartWithIntegrations(
      new IntegrationDto(apiToData, "package reference", false),
      new IntegrationDto(shopToPayments, "calls out to", false));

    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("link", "list", "--scope", "build-unit:core/data");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement link = Assert.Single(answer.Result.GetProperty("links").EnumerateArray());
    Assert.Equal("build-unit:core/api", link.GetProperty("source").GetString());
    Assert.Equal("package-manager", link.GetProperty("sourcePoint").GetString());
    Assert.Equal("build-unit:core/data", link.GetProperty("target").GetString());
    Assert.Equal("package", link.GetProperty("targetPoint").GetString());
    Assert.Equal("package reference", link.GetProperty("pattern").GetString());
    Assert.False(link.GetProperty("isFromCode").GetBoolean());
  }

  [Fact]
  public async Task Targets_PrintsEachTargetsPairsOrRefusedReason()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.RefuseAsTarget(SampleSystem.DataId, "That would make a loop.");
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("link", "targets", "build-unit:core/api", "--point", "package-manager");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement target = Assert.Single(answer.Result.GetProperty("targets").EnumerateArray());
    Assert.Equal("build-unit:core/data", target.GetProperty("item").GetString());
    Assert.Empty(target.GetProperty("pairs").EnumerateArray());
    Assert.Equal("That would make a loop.", target.GetProperty("refusedReason").GetString());
  }

  [Fact]
  public async Task Add_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run(
      "link", "add", "build-unit:core/api", "build-unit:core/data",
      "--source-point", "package-manager", "--target-point", "package", "--pattern", "package-reference");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.AddIntegration), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Equal(SampleSystem.ApiToData(), Assert.Single(openSystem.Current.Integrations).Link);
    Assert.Equal("build-unit:core/data", answer.Result.GetProperty("link").GetProperty("target").GetString());
  }

  [Fact]
  public async Task Remove_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithIntegrations(new IntegrationDto(SampleSystem.ApiToData(), "package reference", false));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run(
      "link", "remove", "build-unit:core/api", "build-unit:core/data",
      "--source-point", "package-manager", "--target-point", "package", "--pattern", "package-reference");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.RemoveIntegration), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Empty(openSystem.Current.Integrations);
  }

  [Fact]
  public async Task Add_NodeEndsUnderAPlan_AddsACodeLink()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(ItemId.Parse("add-payments"), "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(ItemId.Parse("add-payments")), null));
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId);
    CodeOwnerRef data = CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.DataId);
    CodeBoxRef checkout = ScriptNode(openSystem, api, "M:Shop.Checkout.Pay", "Pay", CodeNodeKind.Member);
    CodeBoxRef cart = ScriptNode(openSystem, data, "T:Shop.Cart", "Cart", CodeNodeKind.Type);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run(
      "link", "add", "node:build-unit:core/api#M:Shop.Checkout.Pay", "node:build-unit:core/data#T:Shop.Cart",
      "--source-point", "method", "--target-point", "type", "--pattern", "calls", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    IntegrationRef link = Assert.Single(openSystem.Current.Integrations).Link;
    Assert.Equal(LinkEndRef.ForCode(ItemKind.Member, api, checkout.Key!), link.Source);
    Assert.Equal(LinkEndRef.ForCode(ItemKind.Type, data, cart.Key!), link.Target);
    Assert.Equal("node:build-unit:core/data#T:Shop.Cart", answer.Result.GetProperty("link").GetProperty("target").GetString());
  }

  // Scripts the maps that show a node at the top of its owner, and returns its box.
  [Fact]
  public async Task Revert_UnderAPlan_RevertsIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("link", "revert", "system", "external-system:payments", "--source-point", "system-dependency", "--target-point", "system-dependency-target", "--pattern", "calls-out-to", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForLink(new IntegrationRef(LinkEndRef.ForSystem(ItemId.Parse("shop")), ItemId.Parse("system-dependency"), LinkEndRef.ForExternalSystem(SampleSystem.PaymentsId), ItemId.Parse("system-dependency-target"), ItemId.Parse("calls-out-to"))) }, write.Arguments);
  }

  private static CodeBoxRef ScriptNode(FakeOpenSystem openSystem, CodeOwnerRef owner, string key, string name, CodeNodeKind kind)
  {
    CodeBoxRef node = CodeBoxRef.ForNode(owner, CodeKey.Parse(key));
    CodeScopeRef ownerLevel = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(owner));
    CodeScopeRef nodeLevel = CodeScopeRef.ForBox(node);
    CodeBoxDto box = new CodeBoxDto(node, name, "«x»", kind, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeCrumbDto[] path = { new CodeCrumbDto("owner", ownerLevel), new CodeCrumbDto(name, nodeLevel) };
    openSystem.ScriptCodeMap(ownerLevel, new CodeMapDto(new[] { box }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    openSystem.ScriptCodeMap(nodeLevel, new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), path));
    return node;
  }

  [Fact]
  public async Task Add_BetweenRegions_PrintsTheLink()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run(
      "link", "add", "region:ui", "region:domain",
      "--source-point", "dependent-region", "--target-point", "needed-region", "--pattern", "depends-on");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(UiDependsOnDomain(), Assert.Single(openSystem.Current.Integrations).Link);
    JsonElement link = answer.Result.GetProperty("link");
    Assert.Equal("region:ui", link.GetProperty("source").GetString());
    Assert.Equal("region:domain", link.GetProperty("target").GetString());
    Assert.Equal("depends on", link.GetProperty("pattern").GetString());
  }

  [Fact]
  public async Task Targets_OfARegion_AreTheOtherRegions()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    foreach (string id in new[] { "ui", "domain" })
    {
      openSystem.AddRegion(ItemId.Parse(id), id, null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    }

    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("link", "targets", "region:ui", "--point", "dependent-region");

    // Then
    JsonElement target = Assert.Single(answer.Result.GetProperty("targets").EnumerateArray());
    Assert.Equal("region:domain", target.GetProperty("item").GetString());
  }

  [Fact]
  public async Task List_WithARegionScope_PrintsItsConnections()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithIntegrations(
      new IntegrationDto(SampleSystem.ApiToData(), "package reference", false),
      new IntegrationDto(UiDependsOnDomain(), "depends on", false));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("link", "list", "--scope", "region:domain");

    // Then
    JsonElement link = Assert.Single(answer.Result.GetProperty("links").EnumerateArray());
    Assert.Equal("region:ui", link.GetProperty("source").GetString());
  }

  private static IntegrationRef UiDependsOnDomain()
  {
    return new IntegrationRef(
      LinkEndRef.ForRegion(ItemId.Parse("ui")),
      ItemId.Parse("dependent-region"),
      LinkEndRef.ForRegion(ItemId.Parse("domain")),
      ItemId.Parse("needed-region"),
      ItemId.Parse("depends-on"));
  }
}
