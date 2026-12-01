using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;

namespace VizArchitect.App.Cli.Tests;

public class CommandTreeTests
{
  [Fact]
  public async Task UnknownCommand_ExitsTwoWithAUsageError()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("no-such-command");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.False(answer.Json.GetProperty("ok").GetBoolean());
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
  }
}
