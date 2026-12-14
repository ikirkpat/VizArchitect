using VizArchitect.Core.Api;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Maps threads between Core and the Api: where a comment is made, in both directions, and whole
/// threads out to front ends.
/// </summary>
public static class ThreadMapper
{
  /// <summary>
  /// Where a comment is made, in Core's terms. A build unit named as its code box becomes the
  /// build unit, so both ways of naming it find the same threads.
  /// </summary>
  public static ThreadPlace PlaceOf(ThreadPlaceDto place)
  {
    if (place.IsInsideWorld)
    {
      return ThreadPlace.InsideWorld();
    }

    if (place.Inside is Api.PlanItemRef scope)
    {
      return ThreadPlace.InsideOf(PlanMapper.ToDomain(scope));
    }

    return ThreadPlace.OnItems(place.Targets.Select(TargetOf).ToList());
  }

  /// <summary>
  /// A node or line, in Core's terms.
  /// </summary>
  public static NoteTarget TargetOf(NoteTargetRef target)
  {
    if (target.Line is NoteLineRef line)
    {
      Planning.PlanItemRef from = PlanMapper.ToDomain(line.From);
      Planning.PlanItemRef to = PlanMapper.ToDomain(line.To);
      return NoteTarget.ForLine(new NoteLine(from, to, line.PatternId));
    }

    return NoteTarget.ForItem(PlanMapper.ToDomain(target.Item!.Value));
  }

  /// <summary>
  /// A thread for front ends, its notes marked as this app's own when their author is
  /// <paramref name="appAuthor"/>: the same name and the same kind of app.
  /// </summary>
  public static ThreadDto ThreadOf(NoteThread thread, NoteAuthor appAuthor)
  {
    ThreadPlaceDto place = PlaceOf(thread.Place);
    NoteDto comment = NoteOf(thread.Comment, appAuthor);
    List<NoteDto> replies = thread.Replies.Select(reply => NoteOf(reply, appAuthor)).ToList();
    return new ThreadDto(thread.Id, place, comment, replies);
  }

  /// <summary>
  /// A thread for the comments list: the thread, its targets named as <paramref name="shown"/>
  /// names them, the name of the node an inside comment is inside, and the view it shows in.
  /// </summary>
  /// <param name="thread">The thread, with only the targets found now.</param>
  /// <param name="appAuthor">This app's author, to mark its own notes.</param>
  /// <param name="shown">The system as the plan shows it.</param>
  /// <param name="grouping">How build units' code is grouped, for the view it shows in.</param>
  public static ListedThreadDto ListedOf(NoteThread thread, NoteAuthor appAuthor, SoftwareSystem shown, CodeGrouping grouping)
  {
    ThreadDto dto = ThreadOf(thread, appAuthor);
    List<NamedTargetDto> targets = thread.Place.Targets.Select(target => NamedTargetOf(target, shown)).ToList();
    string? insideName = thread.Place.Inside is null ? null : PlanItemNames.Of(thread.Place.Inside, shown);
    Planning.PlanItemRef? shownPlace = ThreadShownPlace.For(thread.Place, shown, grouping);
    ThreadViewRef showsIn = ViewOf(shownPlace, grouping);
    return new ListedThreadDto(dto, targets, insideName, showsIn);
  }

  /// <summary>
  /// Where a comment is made, in the Api's terms.
  /// </summary>
  public static ThreadPlaceDto PlaceOf(ThreadPlace place)
  {
    if (place.IsInsideWorld)
    {
      return ThreadPlaceDto.InsideWorld();
    }

    if (place.Inside is Planning.PlanItemRef scope)
    {
      Api.PlanItemRef scopeRef = PlanMapper.ToRef(scope);
      return ThreadPlaceDto.InsideOf(scopeRef);
    }

    List<NoteTargetRef> targets = place.Targets.Select(TargetRefOf).ToList();
    return ThreadPlaceDto.OnItems(targets);
  }

  /// <summary>
  /// A node or line, in the Api's terms.
  /// </summary>
  public static NoteTargetRef TargetRefOf(NoteTarget target)
  {
    if (target.Line is NoteLine line)
    {
      Api.PlanItemRef from = PlanMapper.ToRef(line.From);
      Api.PlanItemRef to = PlanMapper.ToRef(line.To);
      return NoteTargetRef.ForLine(new NoteLineRef(from, to, line.PatternId));
    }

    Api.PlanItemRef item = PlanMapper.ToRef(target.Item!);
    return NoteTargetRef.ForItem(item);
  }

  /// <summary>
  /// How a node or line is named in a message: its ID, key or name, and both ends for a line.
  /// </summary>
  public static string NameOf(NoteTarget target)
  {
    if (target.Line is NoteLine line)
    {
      return $"the line from {NameOf(line.From)} to {NameOf(line.To)}";
    }

    return NameOf(target.Item!);
  }

  private static NamedTargetDto NamedTargetOf(NoteTarget target, SoftwareSystem shown)
  {
    NoteTargetRef targetRef = TargetRefOf(target);
    if (target.Line is NoteLine line)
    {
      string fromName = PlanItemNames.Of(line.From, shown);
      string toName = PlanItemNames.Of(line.To, shown);
      return new NamedTargetDto(targetRef, fromName, toName);
    }

    string name = PlanItemNames.Of(target.Item!, shown);
    return new NamedTargetDto(targetRef, name, null);
  }

  private static ThreadViewRef ViewOf(Planning.PlanItemRef? scope, CodeGrouping grouping)
  {
    if (scope is null)
    {
      return new ThreadViewRef(null, grouping);
    }

    Api.PlanItemRef scopeRef = PlanMapper.ToRef(scope);
    return new ThreadViewRef(scopeRef, grouping);
  }

  private static NoteDto NoteOf(Note note, NoteAuthor appAuthor)
  {
    NoteAuthorDto author = new NoteAuthorDto(note.Author.Name, note.Author.IsAgent);
    bool isMine = note.Author == appAuthor;
    return new NoteDto(note.Id, note.Text, author, note.WrittenAt, note.EditedAt, isMine);
  }

  private static string NameOf(Planning.PlanItemRef item)
  {
    if (item.IsFlowStep)
    {
      return $"step {item.StepKey} of {item.CodeKey}";
    }

    if (item.CodeKey is not null)
    {
      return item.CodeKey.Value;
    }

    if (item.CodeOwner?.PackageKey is string packageKey)
    {
      return packageKey;
    }

    return item.Id?.Value ?? item.PackageName ?? item.Kind.ToString();
  }
}
