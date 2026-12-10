using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Turns a plan's threads into the <c>threads</c> a plan file holds, and back.
/// </summary>
public static class ThreadFiles
{
  /// <summary>Why a saved thread with no notes is refused.</summary>
  public const string NoCommentReason = "A thread has no comment.";

  /// <summary>
  /// The threads as a plan file holds them, or null when there are none, so the file leaves them out.
  /// </summary>
  public static IReadOnlyList<ThreadFileDocument>? ToDocument(PlanThreads threads)
  {
    if (threads.All.Count == 0)
    {
      return null;
    }

    return threads.All.Select(ToDocument).ToList();
  }

  /// <summary>
  /// The threads a plan file holds; none when it has no <c>threads</c>.
  /// </summary>
  /// <exception cref="DomainRuleException">A thread names an item with a bad ID or key, or has no comment.</exception>
  public static PlanThreads FromDocument(IReadOnlyList<ThreadFileDocument>? documents)
  {
    if (documents is null)
    {
      return PlanThreads.Empty;
    }

    return PlanThreads.Of(documents.Select(FromDocument).ToList());
  }

  private static ThreadFileDocument ToDocument(NoteThread thread)
  {
    ThreadPlace place = thread.Place;
    List<NoteTargetFileDocument>? targets = null;
    if (place.Targets.Count > 0)
    {
      targets = place.Targets.Select(ToDocument).ToList();
    }

    PlanItemFileDocument? inside = place.Inside is null ? null : PlanFiles.ToDocument(place.Inside);
    List<NoteFileDocument> notes = thread.Notes.Select(ToDocument).ToList();
    return new ThreadFileDocument(thread.Id, targets, inside, place.IsInsideWorld, notes);
  }

  private static NoteTargetFileDocument ToDocument(NoteTarget target)
  {
    if (target.Line is NoteLine line)
    {
      PlanItemFileDocument from = PlanFiles.ToDocument(line.From);
      PlanItemFileDocument to = PlanFiles.ToDocument(line.To);
      return new NoteTargetFileDocument(From: from, To: to, PatternId: line.PatternId?.Value);
    }

    return new NoteTargetFileDocument(Item: PlanFiles.ToDocument(target.Item!));
  }

  private static NoteFileDocument ToDocument(Note note)
  {
    return new NoteFileDocument(note.Id, note.Text, note.Author.Name, note.Author.IsAgent, note.WrittenAt, note.EditedAt);
  }

  private static NoteThread FromDocument(ThreadFileDocument document)
  {
    if (document.Notes.Count == 0)
    {
      throw new DomainRuleException(NoCommentReason);
    }

    List<Note> notes = document.Notes.Select(FromDocument).ToList();
    return new NoteThread(document.Id, PlaceOf(document), notes[0], notes.Skip(1).ToList());
  }

  private static ThreadPlace PlaceOf(ThreadFileDocument document)
  {
    if (document.InsideWorld)
    {
      return ThreadPlace.InsideWorld();
    }

    if (document.Inside is not null)
    {
      return ThreadPlace.InsideOf(PlanFiles.FromDocument(document.Inside));
    }

    IReadOnlyList<NoteTargetFileDocument> targets = document.Targets ?? Array.Empty<NoteTargetFileDocument>();
    return ThreadPlace.OnItems(targets.Select(FromDocument).ToList());
  }

  private static NoteTarget FromDocument(NoteTargetFileDocument document)
  {
    if (document.Item is not null)
    {
      return NoteTarget.ForItem(PlanFiles.FromDocument(document.Item));
    }

    PlanItemRef from = PlanFiles.FromDocument(document.From!);
    PlanItemRef to = PlanFiles.FromDocument(document.To!);
    ItemId? patternId = document.PatternId is null ? null : ItemId.Parse(document.PatternId);
    return NoteTarget.ForLine(new NoteLine(from, to, patternId));
  }

  private static Note FromDocument(NoteFileDocument document)
  {
    NoteAuthor author = new NoteAuthor(document.AuthorName, document.AuthorIsAgent);
    return new Note(document.Id, document.Text, author, document.WrittenAt, document.EditedAt);
  }
}
