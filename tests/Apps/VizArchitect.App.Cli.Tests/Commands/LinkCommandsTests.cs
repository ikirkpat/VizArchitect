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
}
