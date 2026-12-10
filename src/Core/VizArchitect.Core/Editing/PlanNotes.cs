using VizArchitect.Core.Api;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Storage;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing;

/// <summary>
/// The open plan's threads, and the one way notes are written. Notes have their own write path
/// beside <see cref="OpenSystem.Apply"/>: a write needs no edit lock, never joins the unsaved
/// work, and goes straight to the plan's file. A plan never saved holds its threads here until its
/// first save writes them (<see cref="Flush"/>). Every write raises <see cref="NotesChanged"/>,
/// never <see cref="OpenSystem.Changed"/>.
/// </summary>
public sealed class PlanNotes
{
  private readonly IPlanNoteStore store;
  private readonly INoteAuthorFinder authorFinder;
  private readonly IClock clock;
  private readonly Func<string?> codeLocation;
  private readonly Func<Func<Task>, Task> aroundWrite;
  private NoteAuthor? author;
  private string? planFile;
  private bool isSaved;

  /// <summary>
  /// Creates the notes of an open system, with no plan open.
  /// </summary>
  /// <param name="store">Reads and writes plan files' threads.</param>
  /// <param name="authorFinder">Finds who writes this app's notes; asked once, on the first write.</param>
  /// <param name="clock">Tells the time each note is written or edited.</param>
  /// <param name="codeLocation">The code location in use, for finding the author.</param>
  /// <param name="aroundWrite">Runs each write to a file; the open system uses it to keep its folder stamp current.</param>
  public PlanNotes(
    IPlanNoteStore store,
    INoteAuthorFinder authorFinder,
    IClock clock,
    Func<string?> codeLocation,
    Func<Func<Task>, Task>? aroundWrite = null)
  {
    this.store = store;
    this.authorFinder = authorFinder;
    this.clock = clock;
    this.codeLocation = codeLocation;
    this.aroundWrite = aroundWrite ?? (write => write());
  }

  /// <summary>
  /// Raised after a note is written here, and after notes another app wrote are read; screens
  /// read the threads again.
  /// </summary>
  public event EventHandler? NotesChanged;

  /// <summary>The open plan's file the notes follow; null with no plan open.</summary>
  public string? PlanFile => planFile;

  /// <summary>The open plan's threads as last read or written; none with no plan open.</summary>
  public PlanThreads Threads { get; private set; } = PlanThreads.Empty;

  /// <summary>
  /// The author this app writes notes as: found on first use, then kept for the open system's life.
  /// </summary>
  public NoteAuthor Author
  {
    get
    {
      if (author is null)
      {
        NoteAuthorDto found = authorFinder.AuthorFor(codeLocation());
        author = new NoteAuthor(found.Name, found.IsAgent);
      }

      return author;
    }
  }

  /// <summary>
  /// Follows the open plan's file. Another file's threads are read from it when it's saved, or
  /// start empty when it isn't; the same file again changes nothing.
  /// </summary>
  /// <param name="planFile">The open plan's file, or null with no plan open.</param>
  /// <param name="isSaved">Whether the plan has been written to that file yet.</param>
  public void UsePlanFile(string? planFile, bool isSaved)
  {
    if (planFile == this.planFile)
    {
      this.isSaved = this.isSaved || isSaved;
      return;
    }

    this.planFile = planFile;
    this.isSaved = isSaved;
    Threads = ReadOrEmpty();
  }

  /// <summary>
  /// Holds the open plan's threads for its new file, which isn't written yet: the plan was moved
  /// or renamed there. The next save writes them there (<see cref="Flush"/>).
  /// </summary>
  /// <param name="newPlanFile">The plan's new file.</param>
  public void CarryOver(string newPlanFile)
  {
    planFile = newPlanFile;
    isSaved = false;
  }

  /// <summary>
  /// Writes the threads held for a plan file not written before, now that the plan's save wrote
  /// it, keeping any threads already in it. Does nothing when nothing is held.
  /// </summary>
  /// <exception cref="IOException">The plan file couldn't be read or written, or another app kept writing it.</exception>
  /// <exception cref="UnauthorizedAccessException">The plan file can't be written by this app.</exception>
  public async Task Flush()
  {
    if (planFile is null || isSaved)
    {
      return;
    }

    string file = planFile;
    PlanThreads held = Threads;
    isSaved = true;
    if (held.All.Count == 0)
    {
      return;
    }

    PlanThreads? written = null;
    await aroundWrite(() => store.Update(file, onDisk => written = WithHeld(onDisk, held)));
    Threads = written!;
  }

  /// <summary>
  /// Reads the open plan file's threads again, after another app may have written it, and raises
  /// <see cref="NotesChanged"/> when they differ from the ones held. A file that can't be read now
  /// leaves them as they are.
  /// </summary>
  public async Task Reread()
  {
    if (planFile is null || !isSaved)
    {
      return;
    }

    PlanThreads read;
    try
    {
      read = await store.ThreadsIn(planFile);
    }
    catch (Exception exception) when (exception is SystemFolderException or IOException or UnauthorizedAccessException)
    {
      return;
    }

    if (read.IsSameAs(Threads))
    {
      return;
    }

    Threads = read;
    NotesChanged?.Invoke(this, EventArgs.Empty);
  }

  /// <summary>
  /// Everything in the open plan's saved file but its threads, as text; null with no plan open, a
  /// plan never saved, or a file that can't be read now.
  /// </summary>
  public async Task<string?> PlanPartOfOpenFile()
  {
    if (planFile is null || !isSaved)
    {
      return null;
    }

    try
    {
      return await store.PlanPartOf(planFile);
    }
    catch (Exception exception) when (exception is SystemFolderException or IOException or UnauthorizedAccessException)
    {
      return null;
    }
  }

  /// <summary>
  /// Starts a thread in the open plan as this app's author, now.
  /// </summary>
  /// <exception cref="InvalidOperationException">No plan is open.</exception>
  /// <exception cref="DomainRuleException">The text is blank.</exception>
  /// <exception cref="IOException">The plan file couldn't be written.</exception>
  /// <exception cref="UnauthorizedAccessException">The plan file can't be written by this app.</exception>
  public Task Start(ThreadPlace place, string text)
  {
    NoteAuthor by = Author;
    DateTimeOffset now = clock.Now;
    return Write(threads => threads.Start(place, text, by, now));
  }

  /// <summary>
  /// Adds a reply at the end of a thread, written as this app's author, now.
  /// </summary>
  /// <param name="threadId">The thread's ID.</param>
  /// <param name="text">The reply's Markdown text.</param>
  /// <exception cref="DomainRuleException">The text is blank, or the thread isn't in the plan.</exception>
  /// <exception cref="IOException">The plan file couldn't be read or written, or another app kept writing it.</exception>
  public Task Reply(string threadId, string text)
  {
    NoteAuthor by = Author;
    DateTimeOffset now = clock.Now;
    return Write(threads => threads.Reply(threadId, text, by, now));
  }

  /// <summary>
  /// Changes one of this app author's notes, marking it edited now.
  /// </summary>
  /// <param name="threadId">The note's thread.</param>
  /// <param name="noteId">The note.</param>
  /// <param name="text">The new Markdown text.</param>
  /// <exception cref="DomainRuleException">The text is blank, there's no such thread or note, or it isn't this app author's.</exception>
  /// <exception cref="IOException">The plan file couldn't be read or written, or another app kept writing it.</exception>
  public Task Edit(string threadId, string noteId, string text)
  {
    NoteAuthor by = Author;
    DateTimeOffset now = clock.Now;
    return Write(threads => threads.Edit(threadId, noteId, text, by, now));
  }

  /// <summary>
  /// Deletes one of this app author's notes; deleting a thread's comment deletes the whole thread.
  /// </summary>
  /// <param name="threadId">The note's thread.</param>
  /// <param name="noteId">The note.</param>
  /// <exception cref="DomainRuleException">There's no such thread or note, or it isn't this app author's.</exception>
  /// <exception cref="IOException">The plan file couldn't be read or written, or another app kept writing it.</exception>
  public Task Remove(string threadId, string noteId)
  {
    NoteAuthor by = Author;
    return Write(threads => threads.Remove(threadId, noteId, by));
  }

  // Makes the change on the file's threads now (or the held ones for a plan never saved), keeps
  // the result, and tells screens.
  private async Task Write(Func<PlanThreads, PlanThreads> change)
  {
    string file = planFile ?? throw new InvalidOperationException("Notes need an open plan.");
    if (!isSaved)
    {
      Threads = change(Threads);
      NotesChanged?.Invoke(this, EventArgs.Empty);
      return;
    }

    PlanThreads? written = null;
    await aroundWrite(() => store.Update(file, threads => written = change(threads)));
    Threads = written!;
    NotesChanged?.Invoke(this, EventArgs.Empty);
  }

  // The threads on disk, then the held ones the file doesn't have yet.
  private static PlanThreads WithHeld(PlanThreads onDisk, PlanThreads held)
  {
    HashSet<string> onDiskIds = onDisk.All.Select(thread => thread.Id).ToHashSet();
    IEnumerable<NoteThread> missing = held.All.Where(thread => !onDiskIds.Contains(thread.Id));
    return PlanThreads.Of(onDisk.All.Concat(missing).ToList());
  }

  // The threads in the open plan's saved file; none for no plan, a plan never saved, or a file
  // that can't be read now.
  private PlanThreads ReadOrEmpty()
  {
    if (planFile is null || !isSaved)
    {
      return PlanThreads.Empty;
    }

    string file = planFile;
    try
    {
      // Called on the desktop's UI thread, so the file is read on a worker thread, as in OpenSystem.Apply.
      return Task.Run(() => store.ThreadsIn(file)).GetAwaiter().GetResult();
    }
    catch (Exception exception) when (exception is SystemFolderException or IOException or UnauthorizedAccessException)
    {
      return PlanThreads.Empty;
    }
  }
}
