using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class PackageGroupCommandsTests
{
  [Fact]
  public async Task Add_WithNameAndPackages_MakesTheGroupAndPrintsIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithLoggingPackages(openSystem);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package-group", "add", "logging", "--name", "Logging", "--package", "Serilog", "--package", "NLog");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.AddPackageGroup), nameof(IOpenSystem.Save) }, openSystem.Calls);
    JsonElement group = answer.Result.GetProperty("packageGroup");
    Assert.Equal("logging", group.GetProperty("id").GetString());
    Assert.Equal("Logging", group.GetProperty("name").GetString());
    Assert.Equal(new[] { "Serilog", "NLog" }, group.GetProperty("packages").EnumerateArray().Select(name => name.GetString()));
    Assert.Null(openSystem.LastGroupHome);
  }

  [Fact]
  public async Task Add_UnderAPlan_PrintsPlanIdAndNewStatus()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    StartWithLoggingPackages(openSystem);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package-group", "add", "logging", "--name", "Logging", "--package", "Serilog", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("add-payments", answer.Json.GetProperty("planId").GetString());
    JsonElement status = answer.Result.GetProperty("packageGroup").GetProperty("planStatus");
    Assert.Equal(new[] { "new" }, status.EnumerateArray().Select(text => text.GetString()));
  }

  [Fact]
  public async Task Add_WithATakenId_FailsWithRule()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithLoggingPackages(openSystem);
    openSystem.FailNextWith("Another package group already has the ID \"logging\".");
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package-group", "add", "logging", "--name", "Logging", "--package", "Serilog");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
    Assert.Empty(openSystem.Current.PackageGroups);
  }

  [Fact]
  public async Task List_PrintsEveryGroupWithItsPackages()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithLoggingPackages(openSystem);
    openSystem.StartWithPackageGroups(new PackageGroupDto(ItemId.Parse("logging"), "Logging", "Log writers", new[] { "Serilog", "NLog" }));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package-group", "list");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement group = Assert.Single(answer.Result.GetProperty("packageGroups").EnumerateArray());
    Assert.Equal("logging", group.GetProperty("id").GetString());
    Assert.Equal("Log writers", group.GetProperty("description").GetString());
    Assert.Equal(new[] { "Serilog", "NLog" }, group.GetProperty("packages").EnumerateArray().Select(name => name.GetString()));
  }

  [Fact]
  public async Task Show_AnUnknownId_FailsWithRule()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package-group", "show", "logging");

    // Then
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task Join_MovesThePackagesIntoTheGroup()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithLoggingPackages(openSystem);
    openSystem.StartWithPackageGroups(new PackageGroupDto(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package-group", "join", "logging", "NLog");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.MovePackagesToGroup), nameof(IOpenSystem.Save) }, openSystem.Calls);
    JsonElement group = answer.Result.GetProperty("packageGroup");
    Assert.Equal(new[] { "Serilog", "NLog" }, group.GetProperty("packages").EnumerateArray().Select(name => name.GetString()));
  }

  [Fact]
  public async Task Join_AGroupInARegion_ReportsDroppedPlacements()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithLoggingPackages(openSystem);
    openSystem.StartWithPackageGroups(new PackageGroupDto(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }));
    CodeBoxRef nlog = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("nlog@5.2.0"));
    openSystem.PlacementsDropped = new[] { new PlacementDto(nlog, "NLog", "«package»", ItemId.Parse("domain"), "Domain", true) };
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package-group", "join", "logging", "NLog");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    JsonElement dropped = Assert.Single(answer.Result.GetProperty("droppedPlacements").EnumerateArray());
    Assert.Equal("package:nlog@5.2.0", dropped.GetProperty("box").GetString());
    Assert.Equal("domain", dropped.GetProperty("region").GetString());
  }

  [Fact]
  public async Task Leave_TakesThemOutOfAnyGroup()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithLoggingPackages(openSystem);
    openSystem.StartWithPackageGroups(new PackageGroupDto(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog", "NLog" }));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package-group", "leave", "Serilog", "NLog");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.MovePackagesToGroup), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Empty(Assert.Single(openSystem.Current.PackageGroups).PackageNames);
    Assert.Equal(JsonValueKind.Object, answer.Result.ValueKind);
  }

  [Fact]
  public async Task Edit_WithNewIdAndOmittedFields_KeepsTheRest()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithLoggingPackages(openSystem);
    openSystem.StartWithPackageGroups(new PackageGroupDto(ItemId.Parse("logging"), "Logging", "Log writers", new[] { "Serilog" }));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package-group", "edit", "logging", "--new-id", "log-writers");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.EditPackageGroup), nameof(IOpenSystem.Save) }, openSystem.Calls);
    JsonElement group = answer.Result.GetProperty("packageGroup");
    Assert.Equal("log-writers", group.GetProperty("id").GetString());
    Assert.Equal("Logging", group.GetProperty("name").GetString());
    Assert.Equal("Log writers", group.GetProperty("description").GetString());
    Assert.Equal(new[] { "Serilog" }, group.GetProperty("packages").EnumerateArray().Select(name => name.GetString()));
  }

  [Fact]
  public async Task Remove_UngroupsAndPrintsEmpty()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    StartWithLoggingPackages(openSystem);
    openSystem.StartWithPackageGroups(new PackageGroupDto(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog", "NLog" }));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("package-group", "remove", "logging");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.RemovePackageGroup), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Empty(openSystem.Current.PackageGroups);
    Assert.Equal(2, openSystem.Current.ExternalPackages.Count);
    Assert.Empty(answer.Result.EnumerateObject());
  }

  [Fact]
  public async Task Revert_WithPackage_RevertsOnlyThatMembership()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutInWithAPlan(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer group = await run.Run("package-group", "revert", "logging", "--plan", "add-payments");
    CliAnswer membership = await run.Run("package-group", "revert", "logging", "--package", "NLog", "--plan", "add-payments");

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, group.ExitCode);
    Assert.Equal(AnswerWriter.OkExitCode, membership.ExitCode);
    Assert.Equal(2, openSystem.PlanWrites.Count);
    Assert.Equal(new object?[] { PlanItemRef.ForPackageGroup(ItemId.Parse("logging")) }, openSystem.PlanWrites[0].Arguments);
    Assert.Equal(new object?[] { PlanItemRef.ForPackageMembership("NLog") }, openSystem.PlanWrites[1].Arguments);
  }

  private static void StartWithLoggingPackages(FakeOpenSystem openSystem)
  {
    openSystem.StartWithExternalPackages(
      new ExternalPackageDto("serilog@3.1.0", "Serilog", "3.1.0", false),
      new ExternalPackageDto("nlog@5.2.0", "NLog", "5.2.0", false));
  }
}
