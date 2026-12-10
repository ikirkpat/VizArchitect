using System.Text.Json.Serialization;

namespace VizArchitect.Core.Storage;

/// <summary>
/// A note as a plan file holds it.
/// </summary>
/// <param name="Id">The note's ID.</param>
/// <param name="Text">Its Markdown text.</param>
/// <param name="AuthorName">Its author's email or login name.</param>
/// <param name="AuthorIsAgent">Whether an agent wrote it.</param>
/// <param name="WrittenAt">When it was written.</param>
/// <param name="EditedAt">When it was last edited; left out when never edited.</param>
public sealed record NoteFileDocument(
  string Id,
  string Text,
  string AuthorName,
  bool AuthorIsAgent,
  DateTimeOffset WrittenAt,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? EditedAt);
