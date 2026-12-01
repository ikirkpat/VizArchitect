using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;

namespace VizArchitect.App.Cli.Tests.Commands;

public class PatternCommandsTests
{
  [Fact]
  public async Task List_PrintsPatternsAndThePointsOnEachKind()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("patterns", "list");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    List<JsonElement> patterns = answer.Result.GetProperty("patterns").EnumerateArray().ToList();
    Assert.Equal(new[] { "package-reference", "calls-out-to", "calls" }, patterns.Select(pattern => pattern.GetProperty("id").GetString()));
    List<JsonElement> points = answer.Result.GetProperty("points").EnumerateArray().ToList();
    JsonElement buildUnitPoints = points.Single(point => point.GetProperty("itemKind").GetString() == "buildUnit");
    List<string?> sourcePoints = buildUnitPoints.GetProperty("sourcePoints").EnumerateArray()
      .Select(point => point.GetProperty("id").GetString())
      .ToList();
    Assert.Equal(new[] { "package-manager", "source-reference" }, sourcePoints);
  }
}
