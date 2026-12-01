using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;

namespace VizArchitect.App.Cli.Tests.Commands;

public class DescribeCommandTests
{
  [Fact]
  public async Task Describe_ListsEveryCommandWithItsArgumentsOptionsAndResult()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("describe");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    List<JsonElement> commands = answer.Result.GetProperty("commands").EnumerateArray().ToList();
    JsonElement describe = commands.Single(command => command.GetProperty("path").GetString() == "describe");
    Assert.False(string.IsNullOrWhiteSpace(describe.GetProperty("description").GetString()));
    Assert.Empty(describe.GetProperty("arguments").EnumerateArray());
    List<string?> optionNames = describe.GetProperty("options").EnumerateArray()
      .Select(option => option.GetProperty("name").GetString())
      .ToList();
    Assert.Contains("--folder", optionNames);
    Assert.Contains("--text", optionNames);
    Assert.All(commands, command => Assert.False(string.IsNullOrWhiteSpace(command.GetProperty("result").GetString())));
  }
}
