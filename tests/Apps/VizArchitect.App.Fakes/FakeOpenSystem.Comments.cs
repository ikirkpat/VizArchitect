using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Fakes;

/// <summary>
/// The comment members of the fake: threads are kept in memory without Core's rules, and every note
/// write is recorded in <see cref="NoteWrites"/>. Note writes skip the edit lock and never mark
/// unsaved work, as in Core, but need an open plan and refuse blank text; <see cref="FailNextWith"/>
/// still makes the next one fail.
/// </summary>
public sealed partial class FakeOpenSystem
{
  /// <summary>The reason a blank note is refused, as Core refuses it.</summary>
  public const string BlankNoteReason = "A note can't be blank.";

  /// <summary>The author the fake writes notes as: a person, ian@example.com.</summary>
  public static readonly NoteAuthorDto NoteAuthor = new NoteAuthorDto("ian@example.com", false);

  private readonly List<NoteWrite> noteWrites = new List<NoteWrite>();
  private readonly List<ThreadFilter> threadFilters = new List<ThreadFilter>();
  private readonly List<ThreadViewRef> threadViewsAsked = new List<ThreadViewRef>();
  private List<ThreadDto> threads = new List<ThreadDto>();
  private int nextNoteNumber = 1;

  /// <inheritdoc />
  public event EventHandler? NotesChanged;

  /// <summary>Every note write, with its arguments, in order.</summary>
  public IReadOnlyList<NoteWrite> NoteWrites => noteWrites;

  /// <summary>Every filter <see cref="Threads"/> was asked for, in order.</summary>
  public IReadOnlyList<ThreadFilter> ThreadFilters => threadFilters;

  /// <summary>The threads the fake holds now, oldest first.</summary>
  public IReadOnlyList<ThreadDto> HeldThreads => threads;

  /// <summary>
  /// Acts as if notes changed in the plan file (another app wrote them): the fake now holds these
  /// threads, and <see cref="NotesChanged"/> is raised. Records no write.
  /// </summary>
  public void RaiseNotesChanged(params ThreadDto[] newThreads)
  {
    threads = newThreads.ToList();
    NotesChanged?.Invoke(this, EventArgs.Empty);
  }

  /// <summary>The reason a thread the fake doesn't hold is refused.</summary>
  public const string NoSuchThreadReason = "There's no such thread in this plan.";

  /// <inheritdoc />
  /// <remarks>Gives every thread held, whatever the filter; the filter is recorded.</remarks>
  public IReadOnlyList<ThreadDto> Threads(ThreadFilter filter)
  {
    Record(nameof(Threads));
    threadFilters.Add(filter);
    RequirePlanForNotes();
    return threads.ToList();
  }

  /// <summary>
  /// What <see cref="ThreadList"/> gives while a plan is open; empty unless a test sets it. Kept
  /// apart from the held threads, since the fake can't name nodes or place threads.
  /// </summary>
  public IReadOnlyList<ListedThreadDto> ListedThreads { get; set; } = Array.Empty<ListedThreadDto>();

  /// <summary>How many times <see cref="ThreadList"/> was read.</summary>
  public int ThreadListReads { get; private set; }

  /// <inheritdoc />
  /// <remarks>Gives <see cref="ListedThreads"/> while a plan is open, and counts the read.</remarks>
  public IReadOnlyList<ListedThreadDto> ThreadList(CodeGrouping grouping)
  {
    ThreadListReads++;
    if (OpenPlanId is null)
    {
      return Array.Empty<ListedThreadDto>();
    }

    return ListedThreads.ToList();
  }

  /// <summary>Why <see cref="EditNote"/> and <see cref="RemoveNote"/> refuse a note that isn't held.</summary>
  public const string NoSuchNoteReason = "There's no such note.";

  /// <summary>Why <see cref="EditNote"/> and <see cref="RemoveNote"/> refuse a note by another author.</summary>
  public const string NotYourNoteReason = "That note isn't yours.";

  /// <summary>Every view <see cref="ThreadsOn"/> was asked for, in order.</summary>
  public IReadOnlyList<ThreadViewRef> ThreadViewsAsked => threadViewsAsked;

  /// <inheritdoc />
  /// <remarks>
  /// Gives, while a plan is open, every thread held on nodes and lines whatever the view, and the
  /// inside threads of the view's scope (or of the world, for the world view). The view is recorded.
  /// </remarks>
  public IReadOnlyList<ThreadDto> ThreadsOn(ThreadViewRef view)
  {
    threadViewsAsked.Add(view);
    if (OpenPlanId is null)
    {
      return Array.Empty<ThreadDto>();
    }

    return threads.Where(thread => IsShownIn(thread.Place, view)).ToList();
  }

  private static bool IsShownIn(ThreadPlaceDto place, ThreadViewRef view)
  {
    if (place.IsInsideWorld)
    {
      return view.Scope is null;
    }

    return place.Inside is null || place.Inside == view.Scope;
  }

  /// <inheritdoc />
  public ThreadDto Thread(string threadId)
  {
    Record(nameof(Thread));
    RequirePlanForNotes();
    return threads.FirstOrDefault(thread => thread.Id == threadId) ?? throw new DomainRuleException(NoSuchThreadReason);
  }

  /// <inheritdoc />
  public Task StartThread(ThreadPlaceDto place, string text)
  {
    WriteNote(nameof(StartThread), place, text);
    RequireText(text);
    NoteDto comment = NewNote(text);
    ThreadDto thread = new ThreadDto("t-" + comment.Id[2..], place, comment, Array.Empty<NoteDto>());
    threads.Add(thread);
    NotesChanged?.Invoke(this, EventArgs.Empty);
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task Reply(string threadId, string text)
  {
    WriteNote(nameof(Reply), threadId, text);
    RequireText(text);
    int index = threads.FindIndex(thread => thread.Id == threadId);
    if (index < 0)
    {
      throw new DomainRuleException(NoSuchThreadReason);
    }

    ThreadDto thread = threads[index];
    threads[index] = thread with { Replies = thread.Replies.Append(NewNote(text)).ToList() };
    NotesChanged?.Invoke(this, EventArgs.Empty);
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  /// <remarks>Refuses a note whose author isn't <see cref="NoteAuthor"/>.</remarks>
  public Task EditNote(string threadId, string noteId, string text)
  {
    WriteNote(nameof(EditNote), threadId, noteId, text);
    RequireText(text);
    (int index, NoteDto note) = OwnNote(threadId, noteId);
    NoteDto edited = note with { Text = text, EditedAt = DateTimeOffset.UnixEpoch };
    ThreadDto thread = threads[index];
    threads[index] = thread.Comment.Id == noteId
      ? thread with { Comment = edited }
      : thread with { Replies = thread.Replies.Select(reply => reply.Id == noteId ? edited : reply).ToList() };
    NotesChanged?.Invoke(this, EventArgs.Empty);
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  /// <remarks>Refuses a note whose author isn't <see cref="NoteAuthor"/>.</remarks>
  public Task RemoveNote(string threadId, string noteId)
  {
    WriteNote(nameof(RemoveNote), threadId, noteId);
    (int index, NoteDto _) = OwnNote(threadId, noteId);
    ThreadDto thread = threads[index];
    if (thread.Comment.Id == noteId)
    {
      threads.RemoveAt(index);
    }
    else
    {
      threads[index] = thread with { Replies = thread.Replies.Where(reply => reply.Id != noteId).ToList() };
    }

    NotesChanged?.Invoke(this, EventArgs.Empty);
    return Task.CompletedTask;
  }

  // The held thread's index and its note, refused when either is missing or the note isn't this
  // app author's.
  private (int Index, NoteDto Note) OwnNote(string threadId, string noteId)
  {
    int index = threads.FindIndex(thread => thread.Id == threadId);
    if (index < 0)
    {
      throw new DomainRuleException(NoSuchThreadReason);
    }

    ThreadDto thread = threads[index];
    NoteDto? note = new[] { thread.Comment }.Concat(thread.Replies).FirstOrDefault(candidate => candidate.Id == noteId);
    if (note is null)
    {
      throw new DomainRuleException(NoSuchNoteReason);
    }

    if (note.Author != NoteAuthor)
    {
      throw new DomainRuleException(NotYourNoteReason);
    }

    return (index, note);
  }

  // Records a note write, failing it with no plan open or if the test said so; no edit lock is needed.
  private void WriteNote(string methodName, params object?[] arguments)
  {
    Record(methodName);
    noteWrites.Add(new NoteWrite(methodName, arguments));
    RequirePlanForNotes();

    if (nextFailure is null)
    {
      return;
    }

    string message = nextFailure;
    nextFailure = null;
    throw new DomainRuleException(message);
  }

  private void RequirePlanForNotes()
  {
    if (OpenPlanId is null)
    {
      throw new DomainRuleException(NoPlanOpenReason);
    }
  }

  private static void RequireText(string text)
  {
    if (string.IsNullOrWhiteSpace(text))
    {
      throw new DomainRuleException(BlankNoteReason);
    }
  }

  private NoteDto NewNote(string text)
  {
    string id = "n-" + nextNoteNumber.ToString("x8");
    nextNoteNumber++;
    return new NoteDto(id, text, NoteAuthor, PlanTime, null, true);
  }
}

/// <summary>
/// One note write the fake recorded.
/// </summary>
/// <param name="Method">The <see cref="IOpenSystem"/> method called.</param>
/// <param name="Arguments">Its arguments, in order.</param>
public sealed record NoteWrite(string Method, IReadOnlyList<object?> Arguments);
