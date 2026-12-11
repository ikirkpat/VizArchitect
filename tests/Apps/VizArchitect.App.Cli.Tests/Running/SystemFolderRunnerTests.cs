using System.Text.Json;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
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
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null);

    // When
    int exitCode = await runner.Read(call, openSystem => new ComponentOutput(openSystem.Current.Id.Value, openSystem.Current.Name, null));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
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
    CommandCall call = new CommandCall("/elsewhere/shop.vas", false, output, TextWriter.Null);

    // When
    int exitCode = await runner.Read(call, openSystem => new ComponentOutput("x", "x", null));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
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
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null);

    // When
    int exitCode = await runner.Read(call, openSystem => new ComponentOutput("x", "x", null));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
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
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null);

    // When
    int exitCode = await runner.Change(
      call,
      system => system.AddComponent(ItemId.Parse("shipping"), "Shipping", null),
      system => OutputMapper.ComponentOf(system.Current.Components.Last()));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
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
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null);

    // When
    int exitCode = await runner.Change(
      call,
      system => system.AddComponent(ItemId.Parse("shipping"), "Shipping", null),
      system => OutputMapper.SystemOf(system));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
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
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null, null, new PlanArgument("add-payments"));
    ItemId? openWhenAnswering = null;

    // When
    int exitCode = await runner.Read(call, system =>
    {
      openWhenAnswering = system.OpenPlanId;
      return OutputMapper.SystemOf(system);
    });

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(PlanId, openWhenAnswering);
    Assert.Equal("add-payments", answer.Json.GetProperty("planId").GetString());
  }

  [Fact]
  public async Task Read_WithAPlanFileAndNoSystem_OpensThePlansSystemThenThePlanFile()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem("shop", "Shop").Current, "/systems/shop", false);
    sessions.PutSystem("/systems/shop/shop.vas", openSystem);
    sessions.PutPlanFile("/archive/payments.vap", new PlanFileDto("/systems/shop/shop.vas", PlanId, "Add payments", true));
    PlanDto plan = new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, PlanRef.ForFile("/archive/payments.vap"), "/archive/payments.vap", true);
    openSystem.PutPlanFile("/archive/payments.vap", plan);
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null, null, new PlanArgument("/archive/payments.vap"));
    PlanRef? openWhenAnswering = null;

    // When
    int exitCode = await runner.Read(call, system =>
    {
      openWhenAnswering = system.OpenPlanRef;
      return OutputMapper.SystemOf(system);
    });

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Equal(PlanRef.ForFile("/archive/payments.vap"), openWhenAnswering);
  }

  [Fact]
  public async Task Read_WithAPlanFileWhoseSystemIsMissing_FailsAsFolder()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutPlanFile("/archive/payments.vap", new PlanFileDto("/systems/gone/shop.vas", PlanId, "Add payments", false));
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null, null, new PlanArgument("/archive/payments.vap"));

    // When
    int exitCode = await runner.Read(call, system => OutputMapper.SystemOf(system));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
    Assert.Equal(ErrorKinds.Folder, answer.ErrorKind);
    Assert.Equal(string.Format(CliText.PlanSystemFileMissingFormat, "/systems/gone/shop.vas"), answer.Error.GetProperty("message").GetString());
  }

  [Fact]
  public async Task Read_WithAPlanId_OpensThePlansFolderPlanWithThatId()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    PlanDto elsewhere = new PlanDto(PlanId, "Archived payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, PlanRef.ForFile("/archive/add-payments.vap"), "/archive/add-payments.vap", true);
    PlanDto inPlansFolder = new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null);
    openSystem.StartWithPlans(elsewhere, inPlansFolder);
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null, null, new PlanArgument("add-payments"));
    PlanRef? openWhenAnswering = null;

    // When
    await runner.Read(call, system =>
    {
      openWhenAnswering = system.OpenPlanRef;
      return OutputMapper.SystemOf(system);
    });

    // Then
    Assert.Equal(FakePlans.InPlansFolder(PlanId), openWhenAnswering);
  }

  [Fact]
  public async Task Read_UnderAPlan_AnswersWithPlanFile()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    PlanDto plan = new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), "/work/shop/plans/add-payments.vap");
    openSystem.StartWithPlans(plan);
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null, null, new PlanArgument("add-payments"));

    // When
    int exitCode = await runner.Read(call, system => OutputMapper.SystemOf(system));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
    Assert.Equal("/work/shop/plans/add-payments.vap", answer.Json.GetProperty("planFile").GetString());
  }

  [Fact]
  public async Task Read_WithNoSuchPlan_FailsAsRuleWithPlanId()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null, null, new PlanArgument("add-payments"));

    // When
    int exitCode = await runner.Read(call, system => OutputMapper.SystemOf(system));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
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
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.LockBy(EditLockHolder.Desktop, DateTimeOffset.UnixEpoch);
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null, null, new PlanArgument("add-payments"));

    // When
    int exitCode = await runner.Change(
      call,
      system => system.AddComponent(ItemId.Parse("shipping"), "Shipping", null),
      system => OutputMapper.SystemOf(system));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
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
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null);

    // When
    int exitCode = await runner.Change(
      call,
      system => system.AddComponent(ItemId.Parse("core-2"), "Core", null),
      system => OutputMapper.SystemOf(system));

    // Then
    CliAnswer answer = new CliAnswer(exitCode, output.ToString(), "");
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
    CommandCall call = new CommandCall(null, false, new StringWriter(), TextWriter.Null, "session-7");

    // When
    await runner.Change(
      call,
      system => system.AddComponent(ItemId.Parse("shipping"), "Shipping", null),
      system => new EmptyOutput());

    // Then
    Assert.Equal(new[] { "session-7" }, sessions.OpenedEditorIds);
  }

  [Fact]
  public async Task ChangeNotes_OpensTheNamedPlan_RunsTheWrite_DoesNotSaveOrTakeTheLock()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    SystemFolderRunner runner = new SystemFolderRunner(sessions, WorkingFolder);
    StringWriter output = new StringWriter();
    CommandCall call = new CommandCall(null, false, output, TextWriter.Null, null, new PlanArgument("add-payments"));
    ItemId? openWhenWriting = null;

    // When
    int exitCode = await runner.ChangeNotes(
      call,
      system =>
      {
        openWhenWriting = system.OpenPlanId;
        return Task.CompletedTask;
      },
      system => new EmptyOutput());

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, exitCode);
    Assert.Equal(PlanId, openWhenWriting);
    Assert.DoesNotContain(nameof(IOpenSystem.Save), openSystem.Calls);
    Assert.Equal(new string?[] { null }, sessions.OpenedEditorIds);
  }
}
