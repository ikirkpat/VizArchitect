namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// Who wrote a note: an email (or the computer login name when no email was found), and whether an
/// agent or a person wrote it.
/// </summary>
/// <param name="Name">The author's email, or login name.</param>
/// <param name="IsAgent">Whether an agent wrote the note (from the command-line app) rather than a person.</param>
public sealed record NoteAuthor(string Name, bool IsAgent);
