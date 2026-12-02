using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Cli.Tests.Commands;

public class ExternalSystemCommandsTests
{
  [Fact]
  public async Task List_PrintsEveryExternalSystem()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("external-system", "list");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement payments = Assert.Single(answer.Result.GetProperty("externalSystems").EnumerateArray());
    Assert.Equal("payments", payments.GetProperty("id").GetString());
    Assert.Equal("Payments", payments.GetProperty("name").GetString());
  }

  [Fact]
  public async Task Add_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("external-system", "add", "email", "--name", "Email");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.AddExternalSystem), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Equal("email", answer.Result.GetProperty("externalSystem").GetProperty("id").GetString());
  }

  [Fact]
  public async Task Edit_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("external-system", "edit", "payments", "--name", "Card payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.EditExternalSystem), nameof(IOpenSystem.Save) }, openSystem.Calls);
    JsonElement externalSystem = answer.Result.GetProperty("externalSystem");
    Assert.Equal("Card payments", externalSystem.GetProperty("name").GetString());
    Assert.Equal("Takes card payments", externalSystem.GetProperty("description").GetString());
  }

  [Fact]
  public async Task Remove_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("external-system", "remove", "payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.RemoveExternalSystem), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Empty(openSystem.Current.ExternalSystems);
  }

  [Fact]
  public async Task Revert_UnderAPlan_RevertsIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("external-system", "revert", "payments", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForExternalSystem(SampleSystem.PaymentsId) }, write.Arguments);
  }
}
