using VizArchitect.Core.Api;

namespace VizArchitect.Core.IntegrationTests;

/// <summary>
/// Always gives one author, so Core can start without running git.
/// </summary>
public sealed class FixedNoteAuthorFinder : INoteAuthorFinder
{
  /// <summary>The author it gives: a person, ian@example.com.</summary>
  public static readonly NoteAuthorDto Author = new NoteAuthorDto("ian@example.com", false);

  /// <inheritdoc />
  public NoteAuthorDto AuthorFor(string? codeLocationPath) => Author;
}
