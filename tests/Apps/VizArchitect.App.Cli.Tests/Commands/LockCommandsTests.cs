using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;

namespace VizArchitect.App.Cli.Tests.Commands;

public class LockCommandsTests
{
  [Fact]
  public async Task Lock_PrintsTheSessionToken()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("lock");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("session-1", answer.Result.GetProperty("session").GetString());
    Assert.True(answer.Result.TryGetProperty("since", out _));
    Assert.Equal("session-1", sessions.SessionsByFolder[CliRun.DefaultWorkingFolder]);
  }

  [Fact]
  public async Task Unlock_EndsTheSession()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);
    await run.Run("lock");

    // When
    CliAnswer answer = await run.Run("unlock", "--session", "session-1");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { "session-1" }, sessions.EndedSessions);
    Assert.Empty(sessions.SessionsByFolder);
  }
}
