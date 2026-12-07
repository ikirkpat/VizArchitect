using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class PackageCommandsTests
{
  private static readonly PlanDto Payments = new PlanDto(ItemId.Parse("add-payments"), "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(ItemId.Parse("add-payments")), null);

  [Fact]
  public async Task Add_Edit_Remove_UnderAPlan_ChangeIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(Payments);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer added = await run.Run("package", "add", "Stripe", "--version", "1.0", "--plan", "add-payments");
    CliAnswer edited = await run.Run("package", "edit", "Stripe@1.0", "--version", "2.0", "--plan", "add-payments");
    CliAnswer removed = await run.Run("package", "remove", "Stripe@2.0", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, added.ExitCode);
    Assert.Equal(AnswerWriter.OkExitCode, edited.ExitCode);
    Assert.Equal(AnswerWriter.OkExitCode, removed.ExitCode);
    Assert.Equal(new object?[] { "Stripe", "1.0" }, openSystem.PlanWrites[0].Arguments);
    Assert.Equal(new object?[] { "Stripe@1.0", "Stripe", "2.0" }, openSystem.PlanWrites[1].Arguments);
    Assert.Equal(new object?[] { "Stripe@2.0" }, openSystem.PlanWrites[2].Arguments);
    JsonElement package = added.Result.GetProperty("package");
    Assert.Equal("Stripe@1.0", package.GetProperty("key").GetString());
    Assert.Equal("Stripe", package.GetProperty("name").GetString());
    Assert.Equal("1.0", package.GetProperty("version").GetString());
    Assert.Equal("Stripe@2.0", edited.Result.GetProperty("package").GetProperty("key").GetString());
    Assert.Empty(openSystem.Current.ExternalPackages);
  }

  [Fact]
  public async Task Add_PrintsThePackagesGroup()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(Payments);
    openSystem.StartWithPackageGroups(new PackageGroupDto(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package", "add", "Serilog", "--version", "3.1.0", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("logging", answer.Result.GetProperty("package").GetProperty("group").GetString());
  }

  [Fact]
  public async Task Add_WithNoPlan_FailsAsRule()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package", "add", "Stripe", "--version", "1.0");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
    Assert.Empty(openSystem.PlanWrites);
  }

  [Fact]
  public async Task Revert_UnderAPlan_RevertsIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package", "revert", "stripe@1.0", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
    Assert.Equal(new object?[] { PlanItemRef.ForBox(ItemKind.ExternalPackage, CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("stripe@1.0"))) }, write.Arguments);
  }
}
