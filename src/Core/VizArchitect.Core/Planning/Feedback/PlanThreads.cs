using System.Globalization;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// Every thread in one plan, oldest first, and the rules for writing notes in them. It never
/// changes: each write gives back a new one, so the same write can be made again on threads read
/// afresh from the plan file.
/// </summary>
public sealed class PlanThreads
{
  /// <summary>Why a note with no text is refused.</summary>
  public const string BlankNoteReason = "A note can't be blank.";

  /// <summary>Why a thread that isn't in the plan (or is out of date) is refused; {0} is its ID.</summary>
  public const string NoSuchThreadReasonFormat = "There's no thread with the ID \"{0}\" in this plan.";

  /// <summary>Why a note that isn't in the thread is refused; {0} is its ID.</summary>
  public const string NoSuchNoteReasonFormat = "There's no note with the ID \"{0}\" in this thread.";

  /// <summary>Why changing someone else's note is refused.</summary>
  public const string NotYourNoteReason = "Only a note's own author, in the same kind of app, can change or delete it.";

  private const string ThreadIdPrefix = "t-";
  private const string NoteIdPrefix = "n-";
  private const string IdHexFormat = "x8";
  private const long IdCount = 0x1_0000_0000;

  private readonly Random random;

  private PlanThreads(IReadOnlyList<NoteThread> all, Random random)
  {
    All = all;
    this.random = random;
  }

  /// <summary>A plan with no threads.</summary>
  public static PlanThreads Empty { get; } = new PlanThreads(Array.Empty<NoteThread>(), Random.Shared);

  /// <summary>Every thread, oldest first.</summary>
  public IReadOnlyList<NoteThread> All { get; }

  /// <summary>
  /// The threads read from a plan file, in the order the file holds them.
  /// </summary>
  public static PlanThreads Of(IReadOnlyList<NoteThread> threads) => new PlanThreads(threads, Random.Shared);

  /// <summary>
  /// The same threads, making new IDs from <paramref name="ids"/>, so a test can pin them.
  /// </summary>
  public PlanThreads UsingIds(Random ids) => new PlanThreads(All, ids);

  /// <summary>
  /// Whether both hold the same threads with the same notes, in the same order.
  /// </summary>
  public bool IsSameAs(PlanThreads other) => All.SequenceEqual(other.All);

  /// <summary>
  /// Starts a thread with its comment, at the end of the list.
  /// </summary>
  /// <param name="place">Where the comment is made.</param>
  /// <param name="text">The comment's Markdown text.</param>
  /// <param name="author">Who wrote it.</param>
  /// <param name="writtenAt">When it was written.</param>
  /// <exception cref="DomainRuleException">The text is blank.</exception>
  public PlanThreads Start(ThreadPlace place, string text, NoteAuthor author, DateTimeOffset writtenAt)
  {
    RequireText(text);

    string threadId = NewId(ThreadIdPrefix);
    Note comment = new Note(NewId(NoteIdPrefix, threadId), text, author, writtenAt, null);
    NoteThread thread = new NoteThread(threadId, place, comment, Array.Empty<Note>());
    return With(All.Append(thread).ToList());
  }

  /// <summary>
  /// Adds a reply at the end of a thread.
  /// </summary>
  /// <param name="threadId">The thread's ID.</param>
  /// <param name="text">The reply's Markdown text.</param>
  /// <param name="author">Who wrote it.</param>
  /// <param name="writtenAt">When it was written.</param>
  /// <exception cref="DomainRuleException">The text is blank, or there's no thread with that ID.</exception>
  public PlanThreads Reply(string threadId, string text, NoteAuthor author, DateTimeOffset writtenAt)
  {
    RequireText(text);
    NoteThread thread = ThreadWithId(threadId);

    Note reply = new Note(NewId(NoteIdPrefix), text, author, writtenAt, null);
    NoteThread replied = thread with { Replies = thread.Replies.Append(reply).ToList() };
    return With(All.Select(candidate => candidate.Id == threadId ? replied : candidate).ToList());
  }

  /// <summary>
  /// Changes a note's text and marks it edited. Only its own author, in the same kind of app, can.
  /// </summary>
  /// <param name="threadId">The note's thread.</param>
  /// <param name="noteId">The note: the comment or a reply.</param>
  /// <param name="text">The new Markdown text.</param>
  /// <param name="author">Who is editing it.</param>
  /// <param name="editedAt">When it was edited.</param>
  /// <exception cref="DomainRuleException">The text is blank, there's no such thread or note, or the note isn't the author's.</exception>
  public PlanThreads Edit(string threadId, string noteId, string text, NoteAuthor author, DateTimeOffset editedAt)
  {
    RequireText(text);
    NoteThread thread = ThreadWithId(threadId);
    Note note = OwnNote(thread, noteId, author);

    Note edited = note with { Text = text, EditedAt = editedAt };
    NoteThread changed = thread.Comment.Id == noteId
      ? thread with { Comment = edited }
      : thread with { Replies = thread.Replies.Select(reply => reply.Id == noteId ? edited : reply).ToList() };
    return With(All.Select(candidate => candidate.Id == threadId ? changed : candidate).ToList());
  }

  /// <summary>
  /// Deletes a note: a reply goes alone, and the comment takes its whole thread with it, replies
  /// and all. Only its own author, in the same kind of app, can.
  /// </summary>
  /// <param name="threadId">The note's thread.</param>
  /// <param name="noteId">The note: the comment or a reply.</param>
  /// <param name="author">Who is deleting it.</param>
  /// <exception cref="DomainRuleException">There's no such thread or note, or the note isn't the author's.</exception>
  public PlanThreads Remove(string threadId, string noteId, NoteAuthor author)
  {
    NoteThread thread = ThreadWithId(threadId);
    OwnNote(thread, noteId, author);

    if (thread.Comment.Id == noteId)
    {
      return With(All.Where(candidate => candidate.Id != threadId).ToList());
    }

    NoteThread changed = thread with { Replies = thread.Replies.Where(reply => reply.Id != noteId).ToList() };
    return With(All.Select(candidate => candidate.Id == threadId ? changed : candidate).ToList());
  }

  /// <summary>
  /// The thread with this ID.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no thread with that ID.</exception>
  public NoteThread ThreadWithId(string threadId)
  {
    NoteThread? thread = All.FirstOrDefault(candidate => candidate.Id == threadId);
    if (thread is null)
    {
      string reason = string.Format(CultureInfo.InvariantCulture, NoSuchThreadReasonFormat, threadId);
      throw new DomainRuleException(reason);
    }

    return thread;
  }

  private PlanThreads With(IReadOnlyList<NoteThread> threads) => new PlanThreads(threads, random);

  // A note of the thread that the author may change or delete: the same email and kind of app.
  private static Note OwnNote(NoteThread thread, string noteId, NoteAuthor author)
  {
    Note? note = thread.Notes.FirstOrDefault(candidate => candidate.Id == noteId);
    if (note is null)
    {
      string reason = string.Format(CultureInfo.InvariantCulture, NoSuchNoteReasonFormat, noteId);
      throw new DomainRuleException(reason);
    }

    if (note.Author != author)
    {
      throw new DomainRuleException(NotYourNoteReason);
    }

    return note;
  }

  private static void RequireText(string text)
  {
    if (string.IsNullOrWhiteSpace(text))
    {
      throw new DomainRuleException(BlankNoteReason);
    }
  }

  // A thread or note ID no thread or note in the plan has yet (nor the one just made).
  private string NewId(string prefix, string? alsoTaken = null)
  {
    HashSet<string> taken = TakenIds();
    if (alsoTaken is not null)
    {
      taken.Add(alsoTaken);
    }

    string id;
    do
    {
      id = prefix + random.NextInt64(IdCount).ToString(IdHexFormat);
    }
    while (taken.Contains(id));

    return id;
  }

  private HashSet<string> TakenIds()
  {
    IEnumerable<string> threadIds = All.Select(thread => thread.Id);
    IEnumerable<string> noteIds = All.SelectMany(thread => thread.Notes).Select(note => note.Id);
    return threadIds.Concat(noteIds).ToHashSet();
  }
}
