using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Text;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class CodeCommandsTests
{
  [Fact]
  public async Task Generate_RunsAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "generate", "build-unit:core/data");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.GenerateCode), nameof(IOpenSystem.Save) }, openSystem.Calls);
    BuildUnitRef data = new BuildUnitRef(SampleSystem.CoreId, SampleSystem.DataId);
    Assert.Equal(new[] { data }, Assert.Single(openSystem.GenerateCodeRequests));
    JsonElement buildUnit = Assert.Single(answer.Result.GetProperty("buildUnits").EnumerateArray());
    Assert.Equal("data", buildUnit.GetProperty("id").GetString());
    Assert.True(buildUnit.TryGetProperty("lastGeneratedAt", out _));
  }

  [Fact]
  public async Task RefreshAll_RunsAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "refresh-all");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.RefreshAllCode), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Equal(2, answer.Result.GetProperty("buildUnits").GetArrayLength());
  }

  [Fact]
  public async Task Generate_WritesEachReportToTheLog_AndOnlyTheAnswerToOutput()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);

    openSystem.GenerateReports = new[]
    {
      new GenerationProgressDto("Data", 1, 0, 1, GenerationStage.LoadingProject, null, 0, 0),
      new GenerationProgressDto("Data", 1, 0, 1, GenerationStage.ReadingMembers, null, 0, 4),
      new GenerationProgressDto("Data", 1, 0, 1, GenerationStage.ReadingMembers, "Store.Save", 1, 4),
    };

    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "generate", "build-unit:core/data");

    // Then
    string[] expected =
    {
      "[0/1] Data · Loading project…",
      "[0/1] Data · Reading members (4)",
      "[0/1] Data · Reading members · 1/4 Store.Save",
    };
    Assert.Equal(expected, answer.Log.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    Assert.True(answer.Json.GetProperty("ok").GetBoolean());
  }

  [Fact]
  public async Task RefreshAll_WritesEachReportToTheLog()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.GenerateReports = new[] { new GenerationProgressDto("Data", 1, 0, 2, GenerationStage.LoadingProject, null, 0, 0) };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "refresh-all");

    // Then
    Assert.Equal("[0/2] Data · Loading project…" + Environment.NewLine, answer.Log);
  }

  [Fact]
  public async Task Generate_WithParallel_PassesTheLimitToTheRun()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "generate", "build-unit:core/data", "--parallel", "3");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new int?[] { 3 }, openSystem.GenerateLimits);
  }

  [Fact]
  public async Task RefreshAll_WithParallel_PassesTheLimitToTheRun()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "refresh-all", "--parallel", "2");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new int?[] { 2 }, openSystem.GenerateLimits);
  }

  [Theory]
  [InlineData("0")]
  [InlineData("-1")]
  public async Task Generate_WithParallelBelowOne_IsAUsageFailureAndReadsNothing(string limit)
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "generate", "build-unit:core/data", "--parallel", limit);

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Contains(CliText.ParallelBelowOneReason, answer.Error.GetProperty("message").GetString());
    Assert.Empty(openSystem.GenerateCodeRequests);
  }

  [Fact]
  public async Task Generate_WithParallelNotANumber_IsAUsageFailureAndReadsNothing()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "generate", "build-unit:core/data", "--parallel", "x");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Empty(openSystem.GenerateCodeRequests);
  }

  [Fact]
  public async Task Generate_WithoutParallel_PassesNoLimit()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("code", "generate", "build-unit:core/data");

    // Then
    Assert.Equal(new int?[] { null }, openSystem.GenerateLimits);
  }

  [Fact]
  public async Task Generate_WithParallel_AnswerIsUnchanged()
  {
    // Given
    FakeSystemSessions withoutSessions = new FakeSystemSessions();
    SampleSystem.PutIn(withoutSessions);
    FakeSystemSessions withSessions = new FakeSystemSessions();
    SampleSystem.PutIn(withSessions);

    // When
    CliAnswer without = await new CliRun(withoutSessions).Run("code", "generate", "build-unit:core/data");
    CliAnswer with = await new CliRun(withSessions).Run("code", "generate", "build-unit:core/data", "--parallel", "2");

    // Then
    Assert.Equal(
      without.Json.EnumerateObject().Select(property => property.Name),
      with.Json.EnumerateObject().Select(property => property.Name));
    Assert.Equal(
      without.Result.GetProperty("buildUnits").EnumerateArray().Select(buildUnit => buildUnit.GetProperty("id").GetString()),
      with.Result.GetProperty("buildUnits").EnumerateArray().Select(buildUnit => buildUnit.GetProperty("id").GetString()));
  }

  [Fact]
  public async Task CodeGrouping_IsUnknownCommand()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "grouping", "folder");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Empty(openSystem.Calls);
  }
}
