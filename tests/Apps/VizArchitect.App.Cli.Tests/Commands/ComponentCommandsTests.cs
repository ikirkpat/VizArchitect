using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class ComponentCommandsTests
{
  private static readonly PlanDto Payments = new PlanDto(ItemId.Parse("add-payments"), "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(ItemId.Parse("add-payments")), null);

  [Fact]
  public async Task Add_UnderAPlan_ChangesThePlanAndListShowsIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(Payments);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer added = await run.Run("component", "add", "shipping", "--name", "Shipping", "--plan", "add-payments");
    CliAnswer listed = await run.Run("component", "list", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, added.ExitCode);
    Assert.Equal("add-payments", added.Json.GetProperty("planId").GetString());
    Assert.Equal(new[] { nameof(IOpenSystem.OpenPlan), nameof(IOpenSystem.AddComponent), nameof(IOpenSystem.Save), nameof(IOpenSystem.OpenPlan) }, openSystem.Calls);
    List<JsonElement> components = listed.Result.GetProperty("components").EnumerateArray().ToList();
    Assert.Contains(components, component => component.GetProperty("id").GetString() == "shipping");
  }
  [Fact]
  public async Task List_PrintsEveryComponent()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("component", "list");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    List<JsonElement> components = answer.Result.GetProperty("components").EnumerateArray().ToList();
    Assert.Equal(new[] { "core", "billing" }, components.Select(component => component.GetProperty("id").GetString()));
    Assert.Equal("The shop's core", components[0].GetProperty("description").GetString());
  }

  [Fact]
  public async Task Add_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("component", "add", "shipping", "--name", "Shipping", "--description", "Sends parcels");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.AddComponent), nameof(IOpenSystem.Save) }, openSystem.Calls);
    JsonElement component = answer.Result.GetProperty("component");
    Assert.Equal("shipping", component.GetProperty("id").GetString());
    Assert.Equal("Sends parcels", component.GetProperty("description").GetString());
  }

  [Fact]
  public async Task Edit_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("component", "edit", "billing", "--new-id", "payments-core", "--name", "Payments core");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.EditComponent), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Equal("payments-core", answer.Result.GetProperty("component").GetProperty("id").GetString());
    Assert.Equal("Payments core", openSystem.Current.Components[1].Name);
  }

  [Fact]
  public async Task Remove_AppliesAndSaves()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("component", "remove", "billing");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.RemoveComponent), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Empty(answer.Result.EnumerateObject());
    Assert.Single(openSystem.Current.Components);
  }

  [Fact]
  public async Task Revert_UnderAPlan_RevertsIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("component", "revert", "core", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForComponent(SampleSystem.CoreId) }, write.Arguments);
  }

  [Fact]
  public async Task Revert_WithNoPlan_FailsAsRule()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("component", "revert", "core");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
    Assert.Empty(openSystem.PlanWrites);
  }
}
