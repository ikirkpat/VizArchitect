using System.Text.Json;
using VizArchitect.App.Cli.Output;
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
      new GenerationProgressDto("Data", 1, 1, GenerationStage.LoadingProject, null, 0, 0),
      new GenerationProgressDto("Data", 1, 1, GenerationStage.ReadingMembers, null, 0, 4),
      new GenerationProgressDto("Data", 1, 1, GenerationStage.ReadingMembers, "Store.Save", 1, 4),
    };

    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "generate", "build-unit:core/data");

    // Then
    string[] expected =
    {
      "[1/1] Data · Loading project…",
      "[1/1] Data · Reading members (4)",
      "[1/1] Data · Reading members · 1/4 Store.Save",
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
    openSystem.GenerateReports = new[] { new GenerationProgressDto("Data", 1, 2, GenerationStage.LoadingProject, null, 0, 0) };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "refresh-all");

    // Then
    Assert.Equal("[1/2] Data · Loading project…" + Environment.NewLine, answer.Log);
  }

  [Fact]
  public async Task Grouping_SetsItAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("code", "grouping", "folder");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.SetCodeGrouping), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Equal(CodeGrouping.Folder, openSystem.Current.CodeGrouping);
    Assert.Equal("folder", answer.Result.GetProperty("codeGrouping").GetString());
  }
}
