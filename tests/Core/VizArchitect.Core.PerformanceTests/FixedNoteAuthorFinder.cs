using VizArchitect.Core.Api;

namespace VizArchitect.Core.PerformanceTests;

/// <summary>
/// Always gives one author, so Core can start without running git.
/// </summary>
public sealed class FixedNoteAuthorFinder : INoteAuthorFinder
{
  /// <inheritdoc />
  public NoteAuthorDto AuthorFor(string? codeLocationPath) => new NoteAuthorDto("agent@example.com", true);
}
