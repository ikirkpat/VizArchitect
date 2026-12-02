using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Running;

public class SystemFolderRunnerTests
{
  private const string WorkingFolder = "/work/shop";

  private static readonly ItemId PlanId = ItemId.Parse("add-payments");

  [Fact]
  public async Task Read_WithoutSystem_OpensTheCurrentFoldersSystemFile()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem("/work/shop/shop.vas", FakeOpenSystem.NewSystem("shop", "Shop"));
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output);

    // When
    int exitCode = await runner.Read(call, openSystem => new ComponentOutput(openSystem.Current.Id.Value, openSystem.Current.Name, null));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString());
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal("Shop", answer.Result.GetProperty("name").GetString());
  }

  [Fact]
  public async Task Read_WhenTheFolderCantBeRead_FailsWithKindFolder()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.FailOpenWith(new SystemFolderException("This folder isn't a system folder: it has no .vas system file."));
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall("/elsewhere/shop.vas", false, output);

    // When
    int exitCode = await runner.Read(call, openSystem => new ComponentOutput("x", "x", null));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString());
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Folder, answer.ErrorKind);
    Assert.Equal("This folder isn't a system folder: it has no .vas system file.", answer.Error.GetProperty("message").GetString());
  }

  [Fact]
  public async Task Read_WithoutSystemWhenTheFolderHasNoSystemFile_FailsWithKindFolder()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.FailSystemFileInWith(new SystemFolderException("This folder isn't a system folder: it has no .vas system file."));
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output);

    // When
    int exitCode = await runner.Read(call, openSystem => new ComponentOutput("x", "x", null));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString());
    Assert.Equal(ErrorKinds.Folder, answer.ErrorKind);
    Assert.Equal("This folder isn't a system folder: it has no .vas system file.", answer.Error.GetProperty("message").GetString());
  }

  [Fact]
  public async Task Change_AppliesSavesAndPrintsTheResult()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output);

    // When
    int exitCode = await runner.Change(
      call,
      system => system.AddComponent(ItemId.Parse("shipping"), "Shipping", null),
      system => OutputMapper.ComponentOf(system.Current.Components.Last()));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString());
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(new[] { nameof(IOpenSystem.AddComponent), nameof(IOpenSystem.Save) }, openSystem.Calls);
    Assert.Equal(WorkingFolder, openSystem.SavedTo);
    Assert.True(openSystem.IsClosed);
    Assert.Equal("shipping", answer.Result.GetProperty("id").GetString());
  }

  [Fact]
  public async Task Change_WhenLocked_FailsAtOnceWithKindLockedAndTheHolder()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    DateTimeOffset since = new DateTimeOffset(2026, 11, 30, 10, 42, 0, TimeSpan.Zero);
    openSystem.LockBy(EditLockHolder.Desktop, since);
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output);

    // When
    int exitCode = await runner.Change(
      call,
      system => system.AddComponent(ItemId.Parse("shipping"), "Shipping", null),
      system => OutputMapper.SystemOf(system));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString());
    Assert.Equal(AnswerWriter.ErrorExitCode, answer.ExitCode);
    Assert.Equal(ErrorKinds.Locked, answer.ErrorKind);
    JsonElement writtenLock = answer.Error.GetProperty("lock");
    Assert.Equal("desktop", writtenLock.GetProperty("holder").GetString());
    Assert.Equal(since, writtenLock.GetProperty("since").GetDateTimeOffset());
    Assert.Equal(FakeOpenSystem.LockMachine, writtenLock.GetProperty("machine").GetString());
    Assert.DoesNotContain(nameof(IOpenSystem.Save), openSystem.Calls);
    Assert.True(openSystem.IsClosed);
  }

  [Fact]
  public async Task Read_WithAPlan_OpensItBeforeAnswering()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch));
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, null, "add-payments");
    ItemId? openWhenAnswering = null;

    // When
    int exitCode = await runner.Read(call, system =>
    {
      openWhenAnswering = system.OpenPlanId;
      return OutputMapper.SystemOf(system);
    });

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString());
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(PlanId, openWhenAnswering);
    Assert.Equal("add-payments", answer.Json.GetProperty("planId").GetString());
  }

  [Fact]
  public async Task Read_WithNoSuchPlan_FailsAsRuleWithPlanId()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, null, "add-payments");

    // When
    int exitCode = await runner.Read(call, system => OutputMapper.SystemOf(system));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString());
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
    Assert.Equal("add-payments", answer.Json.GetProperty("planId").GetString());
    Assert.True(openSystem.IsClosed);
  }

  [Fact]
  public async Task Change_WhenLocked_FailsWithPlanId()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch));
    openSystem.LockBy(EditLockHolder.Desktop, DateTimeOffset.UnixEpoch);
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, null, "add-payments");

    // When
    int exitCode = await runner.Change(
      call,
      system => system.AddComponent(ItemId.Parse("shipping"), "Shipping", null),
      system => OutputMapper.SystemOf(system));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString());
    Assert.Equal(ErrorKinds.Locked, answer.ErrorKind);
    Assert.Equal("add-payments", answer.Json.GetProperty("planId").GetString());
  }

  [Fact]
  public async Task Change_WhenARuleIsBroken_FailsWithKindRuleAndSavesNothing()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.FailNextWith("Another component is named \"Core\".");
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output);

    // When
    int exitCode = await runner.Change(
      call,
      system => system.AddComponent(ItemId.Parse("core-2"), "Core", null),
      system => OutputMapper.SystemOf(system));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString());
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
    Assert.Equal("Another component is named \"Core\".", answer.Error.GetProperty("message").GetString());
    Assert.DoesNotContain(nameof(IOpenSystem.Save), openSystem.Calls);
  }

  [Fact]
  public async Task Change_WithASession_OpensAsThatSession()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    SampleSystem.PutIn(sessions);
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    CommandCall call = new CommandCall(null, false, new StringWriter(), "session-7");

    // When
    await runner.Change(
      call,
      system => system.AddComponent(ItemId.Parse("shipping"), "Shipping", null),
      system => new EmptyOutput());

    // Then
    Assert.Equal(new[] { "session-7" }, sessions.OpenedEditorIds);
  }
}
