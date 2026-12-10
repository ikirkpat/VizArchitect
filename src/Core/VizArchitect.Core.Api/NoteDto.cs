namespace VizArchitect.Core.Api;

/// <summary>
/// A note in a thread: its comment or a reply.
/// </summary>
/// <param name="Id">The note's ID.</param>
/// <param name="Text">What it says, as Markdown.</param>
/// <param name="Author">Who wrote it.</param>
/// <param name="WrittenAt">When it was written.</param>
/// <param name="EditedAt">When it was last edited; null when never edited.</param>
/// <param name="IsMine">Whether this app's author wrote it (same name, same kind), so it may edit or delete it.</param>
public sealed record NoteDto(
  string Id,
  string Text,
  NoteAuthorDto Author,
  DateTimeOffset WrittenAt,
  DateTimeOffset? EditedAt,
  bool IsMine);
