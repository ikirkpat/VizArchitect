namespace VizArchitect.Core.Api;

/// <summary>
/// A thread in the open plan: its comment and replies, in the order they were written.
/// </summary>
/// <param name="Id">The thread's ID.</param>
/// <param name="Place">Where its comment was made; its targets are only the ones found in the plan now.</param>
/// <param name="Comment">The note that starts it.</param>
/// <param name="Replies">Its replies, oldest first.</param>
public sealed record ThreadDto(
  string Id,
  ThreadPlaceDto Place,
  NoteDto Comment,
  IReadOnlyList<NoteDto> Replies)
{
  /// <inheritdoc />
  public bool Equals(ThreadDto? other)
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
