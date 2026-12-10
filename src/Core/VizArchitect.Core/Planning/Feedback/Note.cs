namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// A note in a thread: the comment that starts it, or a reply. Its text is Markdown.
/// </summary>
/// <param name="Id">The note's ID, unique in its plan file (<c>n-</c> and 8 hex characters).</param>
/// <param name="Text">What the note says, as Markdown.</param>
/// <param name="Author">Who wrote it.</param>
/// <param name="WrittenAt">When it was written.</param>
/// <param name="EditedAt">When its text was last changed; null when never edited.</param>
public sealed record Note(
  string Id,
  string Text,
  NoteAuthor Author,
  DateTimeOffset WrittenAt,
  DateTimeOffset? EditedAt);
