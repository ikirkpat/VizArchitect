using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Cli.Tests.Commands;

public class SystemCommandsTests
{
  [Fact]
  public async Task Show_PrintsTheSystemsDetails()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(CliRun.DefaultSystemFile, FakeOpenSystem.NewSystem("shop", "Shop"));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("shop", answer.Result.GetProperty("id").GetString());
    Assert.Equal("Shop", answer.Result.GetProperty("name").GetString());
    Assert.Equal("namespace", answer.Result.GetProperty("codeGrouping").GetString());
  }

  [Fact]
  public async Task Create_StartsTheSystemAndSavesItInTheFolder()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "create", "/systems/shop", "--id", "shop", "--name", "Shop", "--description", "Online store");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    FakeOpenSystem created = Assert.Single(sessions.Created);
    Assert.Equal("/systems/shop", created.SavedTo);
    Assert.Equal("Online store", created.Current.Description);
    Assert.Equal("shop", answer.Result.GetProperty("id").GetString());
  }

  [Fact]
  public async Task Create_InAFolderThatIsntEmpty_FailsWithKindRuleAndTheReason()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    string reason = "This folder isn't empty. Choose an empty folder or a new one.";
    sessions.AnswerFolderCheck(new FolderCheckDto(false, reason));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "create", "/systems/shop", "--id", "shop", "--name", "Shop");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
    Assert.Equal(reason, answer.Error.GetProperty("message").GetString());
    Assert.Empty(sessions.Created);
  }

  [Fact]
  public async Task Edit_ChangesTheDetailsAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "edit", "--id", "store", "--name", "Store", "--description", "Online store");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.EditSystemDetails), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Equal("Online store", openSystem.Current.Description);
    Assert.Equal("store", answer.Result.GetProperty("id").GetString());
  }

  [Fact]
  public async Task Edit_StartPlanOption_IsNoLongerKnown()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "edit", "--start-plan", "add-payments", "--plan-title", "Add payments");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
  }

  [Fact]
  public async Task Show_HasNoPlansPlanOrChanges()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    string[] planParts = new[] { "plans", "plan", "changes" };
    Assert.DoesNotContain(answer.Result.EnumerateObject(), property => planParts.Contains(property.Name));
  }

  [Fact]
  public async Task Revert_IsNoLongerKnown()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "revert", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
  }

  [Fact]
  public async Task PlanWithNoPlan_IsAUsageError()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("system", "show", "--plan", "add-payments", "--no-plan");

    // Then
    Assert.Equal(AnswerWriter.UsageExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
  }
}
