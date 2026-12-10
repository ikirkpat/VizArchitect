using VizArchitect.Domain.Common;
using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Core.Tests.Planning.Feedback;

namespace VizArchitect.Core.Tests.Editing;

public class PlanNotesTests
{
  private const string PlanFile = "/systems/shop/plans/cache.vap";
  private const string CodeLocation = "/code/shop";

  [Fact]
  public async Task Start_SavedPlan_UpdatesTheStoreWithTheNewThread()
  {
    // Given
    FakePlanNoteStore store = new FakePlanNoteStore();
    PlanNotes notes = NotesFor(store);
    notes.UsePlanFile(PlanFile, true);

    // When
    await notes.Start(PlanThreadsTests.OnOrders, "Why?");

    // Then
    Assert.Equal(new[] { PlanFile }, store.UpdatedFiles);
    NoteThread thread = Assert.Single(store.ThreadsOf(PlanFile).All);
    Assert.Equal("Why?", thread.Comment.Text);
    Assert.Equal(store.ThreadsOf(PlanFile).All, notes.Threads.All);
  }

  [Fact]
  public async Task Start_StampsAuthorAndNow()
  {
    // Given
    FakeClock clock = FakeClock.AtTen();
    PlanNotes notes = NotesFor(new FakePlanNoteStore(), FakeNoteAuthorFinder.Agent(), clock);
    notes.UsePlanFile(PlanFile, true);

    // When
    await notes.Start(PlanThreadsTests.OnOrders, "Why?");

    // Then
    Note comment = Assert.Single(notes.Threads.All).Comment;
    Assert.Equal(new NoteAuthor("ian@example.com", true), comment.Author);
    Assert.Equal(clock.Now, comment.WrittenAt);
  }

  [Fact]
  public async Task Start_RaisesNotesChanged()
  {
    // Given
    PlanNotes notes = NotesFor(new FakePlanNoteStore());
    notes.UsePlanFile(PlanFile, true);
    int timesChanged = 0;
    notes.NotesChanged += (sender, args) => timesChanged++;

    // When
    await notes.Start(PlanThreadsTests.OnOrders, "Why?");

    // Then
    Assert.Equal(1, timesChanged);
  }

  [Fact]
  public async Task Start_FindsTheAuthorOnceForTheOpenSystem()
  {
    // Given
    FakeNoteAuthorFinder finder = FakeNoteAuthorFinder.Person();
    PlanNotes notes = NotesFor(new FakePlanNoteStore(), finder);
    notes.UsePlanFile(PlanFile, true);

    // When
    await notes.Start(PlanThreadsTests.OnOrders, "Why?");
    await notes.Start(PlanThreadsTests.OnOrders, "And this?");

    // Then
    Assert.Equal(new string?[] { CodeLocation }, finder.AskedFor);
  }

  [Fact]
  public async Task Reply_UpdatesTheStoreAndRaisesNotesChanged()
  {
    // Given
    FakePlanNoteStore store = new FakePlanNoteStore();
    PlanNotes notes = NotesFor(store);
    notes.UsePlanFile(PlanFile, true);
    await notes.Start(PlanThreadsTests.OnOrders, "Why?");
    string threadId = notes.Threads.All[0].Id;
    int raised = 0;
    notes.NotesChanged += (sender, args) => raised++;

    // When
    await notes.Reply(threadId, "Because.");

    // Then
    NoteThread thread = Assert.Single(store.ThreadsOf(PlanFile).All);
    Assert.Equal("Because.", Assert.Single(thread.Replies).Text);
    Assert.Equal(1, raised);
  }

  [Fact]
  public async Task Edit_UsesTheAppsAuthorAndNow_AndRaisesNotesChanged()
  {
    // Given
    FakePlanNoteStore store = new FakePlanNoteStore();
    FakeClock clock = FakeClock.AtTen();
    PlanNotes notes = NotesFor(store, clock: clock);
    notes.UsePlanFile(PlanFile, true);
    await notes.Start(PlanThreadsTests.OnOrders, "Why?");
    NoteThread started = notes.Threads.All[0];
    clock.Advance(TimeSpan.FromHours(1));
    int raised = 0;
    notes.NotesChanged += (sender, args) => raised++;

    // When
    await notes.Edit(started.Id, started.Comment.Id, "Why this?");

    // Then
    Note comment = Assert.Single(store.ThreadsOf(PlanFile).All).Comment;
    Assert.Equal("Why this?", comment.Text);
    Assert.Equal(clock.Now, comment.EditedAt);
    Assert.Equal(1, raised);
  }

  [Fact]
  public async Task Remove_UpdatesTheStoreAndRaisesNotesChanged()
  {
    // Given
    FakePlanNoteStore store = new FakePlanNoteStore();
    PlanNotes notes = NotesFor(store);
    notes.UsePlanFile(PlanFile, true);
    await notes.Start(PlanThreadsTests.OnOrders, "Why?");
    NoteThread started = notes.Threads.All[0];
    int raised = 0;
    notes.NotesChanged += (sender, args) => raised++;

    // When
    await notes.Remove(started.Id, started.Comment.Id);

    // Then
    Assert.Empty(store.ThreadsOf(PlanFile).All);
    Assert.Equal(1, raised);
  }

  [Fact]
  public async Task Start_UnsavedPlan_HoldsInMemoryAndWritesNothing()
  {
    // Given
    FakePlanNoteStore store = new FakePlanNoteStore();
    PlanNotes notes = NotesFor(store);
    notes.UsePlanFile(PlanFile, false);

    // When
    await notes.Start(PlanThreadsTests.OnOrders, "Why?");

    // Then
    Assert.Empty(store.UpdatedFiles);
    Assert.Single(notes.Threads.All);
  }

  [Fact]
  public async Task Flush_WritesHeldThreads()
  {
    // Given
    FakePlanNoteStore store = new FakePlanNoteStore();
    PlanNotes notes = NotesFor(store);
    notes.UsePlanFile(PlanFile, false);
    await notes.Start(PlanThreadsTests.OnOrders, "Why?");

    // When
    await notes.Flush();

    // Then
    Assert.Equal("Why?", Assert.Single(store.ThreadsOf(PlanFile).All).Comment.Text);
  }

  [Fact]
  public async Task CarryOver_MovesThreadsToTheNewFile()
  {
    // Given
    const string NewFile = "/archive/cache.vap";
    FakePlanNoteStore store = new FakePlanNoteStore();
    store.Put(PlanFile, PlanThreads.Of(new[] { ThreadResolverTests.ThreadOn(NoteTarget.ForItem(VizArchitect.Core.Planning.PlanItemRef.ForComponent(ItemId.Parse("orders")))) }));
    PlanNotes notes = NotesFor(store);
    notes.UsePlanFile(PlanFile, true);

    // When
    notes.CarryOver(NewFile);
    await notes.Flush();

    // Then
    Assert.Single(notes.Threads.All);
    Assert.Single(store.ThreadsOf(NewFile).All);
    Assert.Equal(new[] { NewFile }, store.UpdatedFiles);
  }

  [Fact]
  public async Task Reread_ThreadsDiffer_RaisesNotesChanged()
  {
    // Given
    FakePlanNoteStore store = new FakePlanNoteStore();
    PlanNotes notes = NotesFor(store);
    notes.UsePlanFile(PlanFile, true);
    store.Put(PlanFile, PlanThreads.Empty.Start(PlanThreadsTests.OnOrders, "Meanwhile", PlanThreadsTests.Ian, PlanThreadsTests.Ten));
    int raised = 0;
    notes.NotesChanged += (sender, args) => raised++;

    // When
    await notes.Reread();

    // Then
    Assert.Equal(1, raised);
    Assert.Equal("Meanwhile", Assert.Single(notes.Threads.All).Comment.Text);
  }

  [Fact]
  public async Task Reread_Same_RaisesNothing()
  {
    // Given
    FakePlanNoteStore store = new FakePlanNoteStore();
    store.Put(PlanFile, PlanThreads.Empty.Start(PlanThreadsTests.OnOrders, "Why?", PlanThreadsTests.Ian, PlanThreadsTests.Ten));
    PlanNotes notes = NotesFor(store);
    notes.UsePlanFile(PlanFile, true);
    int raised = 0;
    notes.NotesChanged += (sender, args) => raised++;

    // When
    await notes.Reread();

    // Then
    Assert.Equal(0, raised);
  }

  internal static PlanNotes NotesFor(FakePlanNoteStore store, FakeNoteAuthorFinder? finder = null, FakeClock? clock = null)
  {
    INoteAuthorFinder usedFinder = finder ?? FakeNoteAuthorFinder.Person();
    IClock usedClock = clock ?? FakeClock.AtTen();
    return new PlanNotes(store, usedFinder, usedClock, () => CodeLocation);
  }
}
