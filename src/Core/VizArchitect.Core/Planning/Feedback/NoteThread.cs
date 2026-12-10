namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// A thread: a comment and its replies, in the order they were written, kept in a plan.
/// </summary>
/// <param name="Id">The thread's ID, unique in its plan file (<c>t-</c> and 8 hex characters).</param>
/// <param name="Place">Where its comment was made.</param>
/// <param name="Comment">The note that starts it.</param>
/// <param name="Replies">The replies after it, oldest first.</param>
public sealed record NoteThread(
  string Id,
  ThreadPlace Place,
  Note Comment,
  IReadOnlyList<Note> Replies)
{
  /// <summary>The comment and every reply, in order.</summary>
  public IReadOnlyList<Note> Notes => new[] { Comment }.Concat(Replies).ToList();

  /// <summary>The thread's last note: its last reply, or the comment when it has none.</summary>
  public Note LastNote => Replies.Count > 0 ? Replies[^1] : Comment;

  /// <inheritdoc />
  public bool Equals(NoteThread? other)
  {
    if (other is null)
    {
      return false;
    }

    return Id == other.Id && Place == other.Place && Comment == other.Comment && Replies.SequenceEqual(other.Replies);
  }

  /// <inheritdoc />
  public override int GetHashCode() => HashCode.Combine(Id, Comment);
}
