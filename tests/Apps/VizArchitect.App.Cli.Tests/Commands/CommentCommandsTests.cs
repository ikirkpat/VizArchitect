using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Commands;

public class CommentCommandsTests
{
  private const string PlanText = "add-payments";
  private static readonly ItemId PlanId = ItemId.Parse(PlanText);
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly NoteTargetRef Core = NoteTargetRef.ForItem(PlanItemRef.ForComponent(SampleSystem.CoreId));
  private static readonly NoteTargetRef Api = NoteTargetRef.ForItem(PlanItemRef.ForBuildUnit(SampleSystem.CoreId, SampleSystem.ApiId));

  [Fact]
  public async Task Add_OneTarget_StartsAThreadOnIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "add", "component:core", "--message", "Why?", "--plan", PlanText);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(nameof(IOpenSystem.StartThread), write.Method);
    Assert.Equal(new object?[] { ThreadPlaceDto.OnItems(new[] { Core }), "Why?" }, write.Arguments);
    Assert.Empty(answer.Result.EnumerateObject());
  }

  [Fact]
  public async Task Add_SeveralTargets_StartsOneThreadOnAll()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("comment", "add", "component:core", "build-unit:core/api", "--message", "Why?", "--plan", PlanText);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(ThreadPlaceDto.OnItems(new[] { Core, Api }), write.Arguments[0]);
  }

  [Fact]
  public async Task Add_Inside_OnTheOneBox()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("comment", "add", "component:core", "--inside", "--message", "Why?", "--plan", PlanText);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(ThreadPlaceDto.InsideOf(PlanItemRef.ForComponent(SampleSystem.CoreId)), write.Arguments[0]);
  }

  [Fact]
  public async Task Add_OnARegion_StartsAThread()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "add", "region:domain", "--message", "Too big?", "--plan", PlanText);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    NoteTargetRef domain = NoteTargetRef.ForItem(PlanItemRef.ForRegion(ItemId.Parse("domain")));
    Assert.Equal(ThreadPlaceDto.OnItems(new[] { domain }), write.Arguments[0]);
  }

  [Fact]
  public async Task Add_InsideARegion_StartsAThreadInsideIt()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("comment", "add", "region:domain", "--inside", "--message", "Too big?", "--plan", PlanText);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(ThreadPlaceDto.InsideOf(PlanItemRef.ForRegion(ItemId.Parse("domain"))), write.Arguments[0]);
  }

  [Fact]
  public async Task Add_InsideWithNoTarget_IsOnTheWorldView()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("comment", "add", "--inside", "--message", "Why?", "--plan", PlanText);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(ThreadPlaceDto.InsideWorld(), write.Arguments[0]);
  }

  [Fact]
  public async Task Add_NoTargetWithoutInside_IsAUsageFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "add", "--message", "Why?", "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
    Assert.Empty(openSystem.NoteWrites);
  }

  [Fact]
  public async Task Add_InsideWithTwoTargets_IsAUsageFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "add", "component:core", "build-unit:core/api", "--inside", "--message", "Why?", "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
    Assert.Empty(openSystem.NoteWrites);
  }

  [Fact]
  public async Task Add_NoPlan_IsARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "add", "component:core", "--message", "Why?");

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task Add_BlankMessage_IsARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "add", "component:core", "--message", "  ", "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task Add_WhileTheEditLockIsHeldByAnother_IsNotLocked()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    openSystem.LockBy(EditLockHolder.Desktop, StartedAt);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "add", "component:core", "--message", "Why?", "--plan", PlanText);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    Assert.Single(openSystem.NoteWrites);
    Assert.DoesNotContain(nameof(IOpenSystem.Save), openSystem.Calls);
  }

  [Fact]
  public async Task Add_TakesNoSession()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "add", "component:core", "--message", "Why?", "--session", "s-1", "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
  }

  [Fact]
  public async Task Show_PrintsTheThread()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    NoteDto comment = new NoteDto("n-00000001", "Why?", FakeOpenSystem.NoteAuthor, StartedAt, null, true);
    openSystem.RaiseNotesChanged(new ThreadDto("t-00000001", ThreadPlaceDto.OnItems(new[] { Core }), comment, Array.Empty<NoteDto>()));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "show", "t-00000001", "--plan", PlanText);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    System.Text.Json.JsonElement thread = answer.Result.GetProperty("thread");
    Assert.Equal("t-00000001", thread.GetProperty("id").GetString());
    Assert.Equal("component:core", thread.GetProperty("on")[0].GetString());
    Assert.Equal("Why?", thread.GetProperty("notes")[0].GetProperty("text").GetString());
  }

  [Fact]
  public async Task Show_UnknownThread_IsARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "show", "t-deadbeef", "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task Reply_AddsTheReply()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    openSystem.RaiseNotesChanged(ThreadOn("t-00000001", Core));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "reply", "t-00000001", "--message", "Because.", "--plan", PlanText);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(nameof(IOpenSystem.Reply), write.Method);
    Assert.Equal(new object?[] { "t-00000001", "Because." }, write.Arguments);
  }

  [Fact]
  public async Task Reply_BlankMessage_IsARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    openSystem.RaiseNotesChanged(ThreadOn("t-00000001", Core));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "reply", "t-00000001", "--message", " ", "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task Reply_UnknownThread_IsARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "reply", "t-deadbeef", "--message", "Because.", "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task Edit_ChangesTheNote()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    ThreadDto thread = ThreadOn("t-00000001", Core);
    openSystem.RaiseNotesChanged(thread);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "edit", "t-00000001", thread.Comment.Id, "--message", "Why this?", "--plan", PlanText);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(nameof(IOpenSystem.EditNote), write.Method);
    Assert.Equal(new object?[] { "t-00000001", thread.Comment.Id, "Why this?" }, write.Arguments);
  }

  [Fact]
  public async Task Edit_NotYourNote_IsARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    ThreadDto thread = ThreadOn("t-00000001", Core);
    NoteDto theirs = thread.Comment with { Author = new NoteAuthorDto("kim@example.com", false) };
    openSystem.RaiseNotesChanged(thread with { Comment = theirs });
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "edit", "t-00000001", theirs.Id, "--message", "Why this?", "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task Edit_BlankMessage_IsARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    ThreadDto thread = ThreadOn("t-00000001", Core);
    openSystem.RaiseNotesChanged(thread);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "edit", "t-00000001", thread.Comment.Id, "--message", "", "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task Remove_RemovesTheNote()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    ThreadDto thread = ThreadOn("t-00000001", Core);
    openSystem.RaiseNotesChanged(thread);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "remove", "t-00000001", thread.Comment.Id, "--plan", PlanText);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(nameof(IOpenSystem.RemoveNote), write.Method);
    Assert.Equal(new object?[] { "t-00000001", thread.Comment.Id }, write.Arguments);
  }

  [Fact]
  public async Task Remove_NotYourNote_IsARuleFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    ThreadDto thread = ThreadOn("t-00000001", Core);
    NoteDto theirs = thread.Comment with { Author = new NoteAuthorDto("kim@example.com", false) };
    openSystem.RaiseNotesChanged(thread with { Comment = theirs });
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "remove", "t-00000001", theirs.Id, "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Rule, answer.ErrorKind);
  }

  [Fact]
  public async Task List_PrintsEveryThread()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    openSystem.RaiseNotesChanged(ThreadOn("t-00000001", Core), ThreadOn("t-00000002", Api));
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "list", "--plan", PlanText);

    // Then
    Assert.Equal(AnswerWriter.OkExitCode, answer.ExitCode);
    string?[] ids = answer.Result.GetProperty("threads").EnumerateArray().Select(thread => thread.GetProperty("id").GetString()).ToArray();
    Assert.Equal(new[] { "t-00000001", "t-00000002" }, ids);
    Assert.Equal(new ThreadFilter(null, false), Assert.Single(openSystem.ThreadFilters));
  }

  [Fact]
  public async Task List_On_PassesTheTarget()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("comment", "list", "--on", "component:core", "--plan", PlanText);

    // Then
    Assert.Equal(new ThreadFilter(Core, false), Assert.Single(openSystem.ThreadFilters));
  }

  [Fact]
  public async Task List_Waiting_PassesTheFilter()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    FakeOpenSystem openSystem = PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    await run.Run("comment", "list", "--waiting", "--plan", PlanText);

    // Then
    Assert.Equal(new ThreadFilter(null, true), Assert.Single(openSystem.ThreadFilters));
  }

  [Fact]
  public async Task List_BadOnTarget_IsAUsageFailure()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    PlannedSystemIn(sessions);
    CliRun run = new CliRun(sessions);

    // When
    CliAnswer answer = await run.Run("comment", "list", "--on", "everything", "--plan", PlanText);

    // Then
    Assert.Equal(ErrorKinds.Usage, answer.ErrorKind);
  }

  private static ThreadDto ThreadOn(string id, NoteTargetRef target)
  {
    NoteDto comment = new NoteDto("n-" + id, "Why?", FakeOpenSystem.NoteAuthor, StartedAt, null, true);
    return new ThreadDto(id, ThreadPlaceDto.OnItems(new[] { target }), comment, Array.Empty<NoteDto>());
  }

  internal static FakeOpenSystem PlannedSystemIn(FakeSystemSessions sessions)
  {
    FakeOpenSystem openSystem = SampleSystem.PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
    return openSystem;
  }
}
