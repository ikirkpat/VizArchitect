namespace VizArchitect.Core.Api;

/// <summary>
/// Who wrote a note: an email or login name, and whether an agent or a person wrote it.
/// </summary>
/// <param name="Name">The author's email, or login name when no email was found.</param>
/// <param name="IsAgent">Whether an agent wrote it (the command-line app) rather than a person.</param>
public readonly record struct NoteAuthorDto(string Name, bool IsAgent);
