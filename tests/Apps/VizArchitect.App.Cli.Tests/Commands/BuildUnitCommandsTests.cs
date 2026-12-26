using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class BuildUnitCommandsTests
{
  private static readonly PlanDto Payments = new PlanDto(ItemId.Parse("add-payments"), "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(ItemId.Parse("add-payments")), null);

  [Fact]
  public async Task Remove_UnderAPlan_ListStillShowsIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(Payments);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer removed = await run.Run("build-unit", "remove", "core", "data", "--plan", "add-payments");
    CliAnswer listed = await run.Run("build-unit", "list", "--component", "core", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, removed.ExitCode);
    Assert.Equal("add-payments", removed.Json.GetProperty("planId").GetString());
    List<JsonElement> buildUnits = listed.Result.GetProperty("buildUnits").EnumerateArray().ToList();
    Assert.Contains(buildUnits, buildUnit => buildUnit.GetProperty("id").GetString() == "data");
  }

  [Fact]
  public async Task List_WithComponent_PrintsOnlyItsBuildUnits_WithCodeStatus()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("build-unit", "list", "--component", "core");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    List<JsonElement> buildUnits = answer.Result.GetProperty("buildUnits").EnumerateArray().ToList();
    Assert.Equal(new[] { "api", "data" }, buildUnits.Select(buildUnit => buildUnit.GetProperty("id").GetString()));
    Assert.All(buildUnits, buildUnit => Assert.Equal("core", buildUnit.GetProperty("componentId").GetString()));
    Assert.Equal("src/Api", buildUnits[0].GetProperty("codePath").GetString());
    Assert.Equal("csharp", buildUnits[0].GetProperty("languageAdapter").GetString());
    Assert.Equal(SampleSystem.ApiGeneratedAt, buildUnits[0].GetProperty("lastGeneratedAt").GetDateTimeOffset());
    Assert.Equal(SampleSystem.DataCodeProblem, buildUnits[1].GetProperty("codeProblem").GetString());
  }

  [Fact]
  public async Task Add_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithCodeLocations("/code/shop", null, CodeLocationSource.Machine);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("build-unit", "add", "billing", "worker", "--name", "Worker", "--code-path", "/code/shop/src/Worker/Worker.csproj", "--adapter", "csharp");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.CodePathFor), nameof(IOpenSystem.AddBuildUnit), nameof(IOpenSystem.Save) }, openSystem.Calls);
    JsonElement buildUnit = answer.Result.GetProperty("buildUnit");
    Assert.Equal("billing", buildUnit.GetProperty("componentId").GetString());
    Assert.Equal("src/Worker/Worker.csproj", buildUnit.GetProperty("codePath").GetString());
    Assert.Equal("csharp", buildUnit.GetProperty("languageAdapter").GetString());
  }

  [Fact]
  public async Task Add_WithAdapterTypescript_SavesTypescriptAsTheAdapter()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithCodeLocations("/code/shop", null, CodeLocationSource.Machine);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("build-unit", "add", "billing", "web", "--name", "Web", "--code-path", "/code/shop/web", "--adapter", "typescript");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement buildUnit = answer.Result.GetProperty("buildUnit");
    Assert.Equal("web", buildUnit.GetProperty("codePath").GetString());
    Assert.Equal("typescript", buildUnit.GetProperty("languageAdapter").GetString());
  }

  [Fact]
  public async Task Edit_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("build-unit", "edit", "core", "data", "--new-id", "storage", "--name", "Storage");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.EditBuildUnit), nameof(IOpenSystem.Save) }, openSystem.Calls);
    JsonElement buildUnit = answer.Result.GetProperty("buildUnit");
    Assert.Equal("storage", buildUnit.GetProperty("id").GetString());
    Assert.Equal("Storage", buildUnit.GetProperty("description").GetString());
    Assert.Equal("src/Data", buildUnit.GetProperty("codePath").GetString());
  }

  [Fact]
  public async Task Remove_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("build-unit", "remove", "core", "data");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.RemoveBuildUnit), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Single(openSystem.Current.Components[0].BuildUnits);
  }

  [Fact]
  public async Task Move_UnderAPlan_MovesIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(Payments);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("build-unit", "move", "core", "data", "--to", "billing", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    BuildUnitMove move = Assert.Single(openSystem.BuildUnitMoves);
    Assert.Equal(new[] { new BuildUnitRef(SampleSystem.CoreId, SampleSystem.DataId) }, move.BuildUnits);
    Assert.Equal(SampleSystem.BillingId, move.ToComponentId);
    JsonElement buildUnit = answer.Result.GetProperty("buildUnit");
    Assert.Equal("data", buildUnit.GetProperty("id").GetString());
    Assert.Equal("billing", buildUnit.GetProperty("componentId").GetString());
  }

  [Fact]
  public async Task Move_WithoutAPlan_MovesAndAnswers()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("build-unit", "move", "core", "data", "--to", "billing");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    BuildUnitMove move = Assert.Single(openSystem.BuildUnitMoves);
    Assert.Equal(new[] { new BuildUnitRef(SampleSystem.CoreId, SampleSystem.DataId) }, move.BuildUnits);
    Assert.Contains(nameof(IOpenSystem.Save), openSystem.Calls);
    Assert.Equal("billing", answer.Result.GetProperty("buildUnit").GetProperty("componentId").GetString());
  }

  [Fact]
  public async Task Move_IntoAComponentInARegion_ReportsDroppedPlacements()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CodeBoxRef data = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.DataId));
    openSystem.PlacementsDropped = new[] { new PlacementDto(data, "Data", "«project»", ItemId.Parse("domain"), "Domain", true) };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("build-unit", "move", "core", "data", "--to", "billing");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement dropped = Assert.Single(answer.Result.GetProperty("droppedPlacements").EnumerateArray());
    Assert.Equal("build-unit:core/data", dropped.GetProperty("box").GetString());
    Assert.Equal("domain", dropped.GetProperty("region").GetString());
  }

  [Fact]
  public async Task Revert_UnderAPlan_RevertsIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("build-unit", "revert", "core", "data", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.DataId) }, write.Arguments);
  }
}
