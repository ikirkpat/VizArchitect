using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class BuildUnitCommandsTests
{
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
}
