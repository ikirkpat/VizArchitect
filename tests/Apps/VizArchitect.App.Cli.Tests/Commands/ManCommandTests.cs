using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;

namespace VizArchitect.App.Cli.Tests.Commands;

public sealed class ManCommandTests : IDisposable
{
  private const string ManPageFileName = "vizarchitect.1";
  private const string SamplePage = ".TH VIZARCHITECT 1\n.SH NAME\nvizarchitect \\- a sample page\n";

  private readonly string tempFolder;
  private readonly string docsFolder;

  public ManCommandTests()
  {
    tempFolder = Path.Combine(Path.GetTempPath(), "vizarchitect-man-tests", Guid.NewGuid().ToString("N"));
    docsFolder = Path.Combine(tempFolder, "docs");
    Directory.CreateDirectory(docsFolder);
  }

  public void Dispose()
  {
    Directory.Delete(tempFolder, true);
  }

  [Fact]
  public async Task Man_PrintsOnlyTheRoffPage()
  {
    // Given
    File.WriteAllText(Path.Combine(docsFolder, ManPageFileName), SamplePage);
    CliRun run = new CliRun(new FakeSystemSessions(), docsFolder: docsFolder);

    // When
    CliAnswer answer = await run.Run("man");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(SamplePage, answer.Output);
  }

  [Fact]
  public async Task Man_MentionsVizarchitectPlan()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions(), docsFolder: CliRun.ShippedDocsFolder);

    // When
    CliAnswer answer = await run.Run("man");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Contains("VIZARCHITECT_PLAN", answer.Output);
    Assert.Contains(@"\-\-plan", answer.Output);
  }

  [Fact]
  public async Task Man_WithJson_PrintsThePageInsideTheAnswer()
  {
    // Given
    File.WriteAllText(Path.Combine(docsFolder, ManPageFileName), SamplePage);
    CliRun run = new CliRun(new FakeSystemSessions(), docsFolder: docsFolder);

    // When
    CliAnswer answer = await run.Run("man", "--json");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.True(answer.Json.GetProperty("ok").GetBoolean());
    Assert.Equal(SamplePage, answer.Result.GetProperty("page").GetString());
  }

  [Fact]
  public async Task Man_WhenThePageIsMissing_FailsWithADiskErrorAsJson()
  {
    // Given
    CliRun run = new CliRun(new FakeSystemSessions(), docsFolder: docsFolder);

    // When
    CliAnswer answer = await run.Run("man");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.False(answer.Json.GetProperty("ok").GetBoolean());
    Assert.Equal(ErrorKinds.Disk, answer.ErrorKind);
  }

  [Fact]
  public async Task Man_Install_CopiesThePageIntoXdgDataHome()
  {
    // Given
    File.WriteAllText(Path.Combine(docsFolder, ManPageFileName), SamplePage);
    string dataHome = Path.Combine(tempFolder, "data");
    CliRun run = new CliRun(new FakeSystemSessions(), docsFolder: docsFolder);
    run.SetEnvironment("XDG_DATA_HOME", dataHome);

    // When
    CliAnswer answer = await run.Run("man", "--install");

    // Then
    string expectedManPath = Path.Combine(dataHome, "man");
    string expectedPagePath = Path.Combine(expectedManPath, "man1", ManPageFileName);
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(SamplePage, File.ReadAllText(expectedPagePath));
    Assert.Equal(expectedPagePath, answer.Result.GetProperty("installedTo").GetString());
    Assert.Equal(expectedManPath, answer.Result.GetProperty("manPath").GetString());
  }

  [Fact]
  public async Task Man_Install_WithoutXdgDataHome_UsesHomeLocalShareMan()
  {
    // Given
    File.WriteAllText(Path.Combine(docsFolder, ManPageFileName), SamplePage);
    string home = Path.Combine(tempFolder, "home");
    CliRun run = new CliRun(new FakeSystemSessions(), docsFolder: docsFolder);
    run.SetEnvironment("HOME", home);

    // When
    CliAnswer answer = await run.Run("man", "--install");

    // Then
    string expectedPagePath = Path.Combine(home, ".local", "share", "man", "man1", ManPageFileName);
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(SamplePage, File.ReadAllText(expectedPagePath));
  }

  [Fact]
  public async Task Man_Install_WhenTheManFolderCantBeWritten_FailsWithADiskError()
  {
    // Given
    File.WriteAllText(Path.Combine(docsFolder, ManPageFileName), SamplePage);
    string dataHomeThatIsAFile = Path.Combine(tempFolder, "not-a-folder");
    File.WriteAllText(dataHomeThatIsAFile, string.Empty);
    CliRun run = new CliRun(new FakeSystemSessions(), docsFolder: docsFolder);
    run.SetEnvironment("XDG_DATA_HOME", dataHomeThatIsAFile);

    // When
    CliAnswer answer = await run.Run("man", "--install");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Disk, answer.ErrorKind);
  }
}
