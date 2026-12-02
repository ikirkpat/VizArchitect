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
    Assert.Equal("session-1", sessions.SessionsBySystemFile[CliRun.DefaultSystemFile]);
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
    Assert.Empty(sessions.SessionsBySystemFile);
  }

  [Fact]
  public async Task Lock_WithoutSystemWhenTheFolderHasTwoSystemFiles_FailsWithKindFolder()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem("/work/shop/shop.vas", FakeOpenSystem.NewSystem("shop", "Shop"));
    sessions.PutSystem("/work/shop/store.vas", FakeOpenSystem.NewSystem("store", "Store"));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("lock");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Folder, answer.ErrorKind);
  }

  [Fact]
  public async Task Unlock_WithoutSystemWhenTheFolderHasNoSystemFile_FailsWithKindFolder()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("unlock", "--session", "session-1");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Folder, answer.ErrorKind);
  }
}
