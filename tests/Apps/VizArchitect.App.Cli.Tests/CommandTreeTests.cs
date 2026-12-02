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

  [Fact]
  public async Task Help_NamesTheManPageAndTheDocsFolder()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions());

    // When
    CliAnswer answer = await run.Run("--help");

    // Then
    Assert.Contains("vizarchitect man", answer.Output);
    Assert.Contains("docs folder", answer.Output);
  }

  [Fact]
  public async Task Run_WithTheOldFolderOption_FailsWithKindUsage()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem("/work/shop/shop.vas", FakeOpenSystem.NewSystem("shop", "Shop"));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show", "--folder", "/work/shop");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
  }

  [Fact]
  public async Task Run_WithSystem_OpensThatFileFromTheWorkingFolder()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem("/work/other/other.vas", FakeOpenSystem.NewSystem("other", "Other"));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show", "--system", "../other/other.vas");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("Other", answer.Result.GetProperty("name").GetString());
  }
}
