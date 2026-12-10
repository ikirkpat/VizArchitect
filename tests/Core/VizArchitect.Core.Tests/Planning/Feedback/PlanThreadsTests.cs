using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning.Feedback;

public class PlanThreadsTests
{
  internal static readonly NoteAuthor Ian = new NoteAuthor("ian@example.com", false);
  internal static readonly NoteAuthor Agent = new NoteAuthor("ian@example.com", true);
  internal static readonly DateTimeOffset Ten = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);
  internal static readonly ThreadPlace OnOrders = ThreadPlace.OnItems(new[] { NoteTarget.ForItem(PlanItemRef.ForComponent(ItemId.Parse("orders"))) });

  [Fact]
  public void Start_AddsThreadWithTheCommentAndNoReplies()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty;

    // When
    PlanThreads started = threads.Start(OnOrders, "Why?", Ian, Ten);

    // Then
    NoteThread thread = Assert.Single(started.All);
    Assert.Equal(OnOrders, thread.Place);
    Assert.Equal("Why?", thread.Comment.Text);
    Assert.Equal(Ian, thread.Comment.Author);
    Assert.Equal(Ten, thread.Comment.WrittenAt);
    Assert.Null(thread.Comment.EditedAt);
    Assert.Empty(thread.Replies);
  }

  [Fact]
  public void Start_GivesThreadAndNoteNewIdsUniqueInThePlan()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.UsingIds(new Random(7));

    // When
    PlanThreads started = threads
      .Start(OnOrders, "Why?", Ian, Ten)
      .Start(OnOrders, "And this?", Ian, Ten);

    // Then
    List<string> ids = started.All.SelectMany(thread => new[] { thread.Id, thread.Comment.Id }).ToList();
    Assert.Equal(ids.Count, ids.Distinct().Count());
    Assert.All(started.All, thread => Assert.Matches("^t-[0-9a-f]{8}$", thread.Id));
    Assert.All(started.All, thread => Assert.Matches("^n-[0-9a-f]{8}$", thread.Comment.Id));
    Assert.All(ids, id => ItemId.Parse(id));
  }

  [Fact]
  public void Start_BlankText_ThrowsBlankNoteReason()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty;

    // When
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(() => threads.Start(OnOrders, "  ", Ian, Ten));

    // Then
    Assert.Equal(PlanThreads.BlankNoteReason, refusal.Message);
  }

  [Fact]
  public void Reply_AppendsAfterTheLastNote()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);
    string threadId = threads.All[0].Id;
    PlanThreads once = threads.Reply(threadId, "Because.", Agent, Ten.AddMinutes(1));

    // When
    PlanThreads twice = once.Reply(threadId, "Agreed.", Ian, Ten.AddMinutes(2));

    // Then
    NoteThread thread = Assert.Single(twice.All);
    Assert.Equal(new[] { "Why?", "Because.", "Agreed." }, thread.Notes.Select(note => note.Text));
    Assert.Equal(Agent, thread.Replies[0].Author);
    Assert.Equal(Ten.AddMinutes(2), thread.LastNote.WrittenAt);
    Assert.Equal(thread.Notes.Count, thread.Notes.Select(note => note.Id).Distinct().Count());
  }

  [Fact]
  public void Reply_BlankText_Throws()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);

    // When
    void Reply() => threads.Reply(threads.All[0].Id, "  ", Ian, Ten);

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Reply);
    Assert.Equal(PlanThreads.BlankNoteReason, refusal.Message);
  }

  [Fact]
  public void Reply_NoSuchThread_ThrowsNoSuchThread()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);

    // When
    void Reply() => threads.Reply("t-missing", "Agreed.", Ian, Ten);

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Reply);
    Assert.Contains("t-missing", refusal.Message);
  }

  [Fact]
  public void Edit_ReplacesTextAndSetsEditedAt()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);
    NoteThread started = threads.All[0];

    // When
    PlanThreads edited = threads.Edit(started.Id, started.Comment.Id, "Why this?", Ian, Ten.AddHours(1));

    // Then
    Note comment = Assert.Single(edited.All).Comment;
    Assert.Equal("Why this?", comment.Text);
    Assert.Equal(Ten, comment.WrittenAt);
    Assert.Equal(Ten.AddHours(1), comment.EditedAt);
  }

  [Fact]
  public void Edit_BlankText_Throws()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);
    NoteThread started = threads.All[0];

    // When
    void Edit() => threads.Edit(started.Id, started.Comment.Id, " ", Ian, Ten);

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Edit);
    Assert.Equal(PlanThreads.BlankNoteReason, refusal.Message);
  }

  [Fact]
  public void Edit_NoSuchNote_ThrowsNoSuchNote()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);

    // When
    void Edit() => threads.Edit(threads.All[0].Id, "n-missing", "Why this?", Ian, Ten);

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Edit);
    Assert.Contains("n-missing", refusal.Message);
  }

  [Fact]
  public void Edit_OtherAuthor_ThrowsNotYourNote()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);
    NoteThread started = threads.All[0];
    NoteAuthor someoneElse = new NoteAuthor("kim@example.com", false);

    // When
    void Edit() => threads.Edit(started.Id, started.Comment.Id, "Why this?", someoneElse, Ten);

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Edit);
    Assert.Equal(PlanThreads.NotYourNoteReason, refusal.Message);
  }

  [Fact]
  public void Edit_SameEmailOtherKind_ThrowsNotYourNote()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);
    NoteThread started = threads.All[0];

    // When
    void Edit() => threads.Edit(started.Id, started.Comment.Id, "Why this?", Agent, Ten);

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Edit);
    Assert.Equal(PlanThreads.NotYourNoteReason, refusal.Message);
  }

  [Fact]
  public void Remove_Reply_RemovesOnlyItAndKeepsOrder()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);
    string threadId = threads.All[0].Id;
    PlanThreads replied = threads
      .Reply(threadId, "One", Ian, Ten)
      .Reply(threadId, "Two", Ian, Ten)
      .Reply(threadId, "Three", Ian, Ten);
    string twoId = replied.All[0].Replies[1].Id;

    // When
    PlanThreads removed = replied.Remove(threadId, twoId, Ian);

    // Then
    Assert.Equal(new[] { "Why?", "One", "Three" }, Assert.Single(removed.All).Notes.Select(note => note.Text));
  }

  [Fact]
  public void Remove_Comment_RemovesTheWholeThread()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty
      .Start(OnOrders, "Why?", Ian, Ten)
      .Start(OnOrders, "And this?", Ian, Ten);
    NoteThread first = threads.All[0];
    PlanThreads replied = threads.Reply(first.Id, "Because.", Agent, Ten);

    // When
    PlanThreads removed = replied.Remove(first.Id, first.Comment.Id, Ian);

    // Then
    Assert.Equal("And this?", Assert.Single(removed.All).Comment.Text);
  }

  [Fact]
  public void Remove_OtherAuthor_ThrowsNotYourNote()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);
    NoteThread started = threads.All[0];

    // When
    void Remove() => threads.Remove(started.Id, started.Comment.Id, Agent);

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Remove);
    Assert.Equal(PlanThreads.NotYourNoteReason, refusal.Message);
  }

  [Fact]
  public void Remove_NoSuchNote_ThrowsNoSuchNote()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty.Start(OnOrders, "Why?", Ian, Ten);

    // When
    void Remove() => threads.Remove(threads.All[0].Id, "n-missing", Ian);

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Remove);
    Assert.Contains("n-missing", refusal.Message);
  }

  [Fact]
  public void Start_ReturnsANewInstanceAndLeavesTheOldOneAlone()
  {
    // Given
    PlanThreads threads = PlanThreads.Empty;

    // When
    PlanThreads started = threads.Start(OnOrders, "Why?", Ian, Ten);

    // Then
    Assert.NotSame(threads, started);
    Assert.Empty(threads.All);
  }
}
