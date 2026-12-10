using VizArchitect.Core.Api;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Gives the author the test sets, and keeps the code location paths it was asked for.
/// </summary>
public sealed class FakeNoteAuthorFinder : INoteAuthorFinder
{
  private readonly List<string?> askedFor = new List<string?>();

  /// <summary>
  /// Creates a finder that always gives <paramref name="author"/>.
  /// </summary>
  public FakeNoteAuthorFinder(NoteAuthorDto author)
  {
    Author = author;
  }

  /// <summary>A person, ian@example.com, as the desktop finds them.</summary>
  public static FakeNoteAuthorFinder Person() => new FakeNoteAuthorFinder(new NoteAuthorDto("ian@example.com", false));

  /// <summary>An agent, ian@example.com, as the command-line app finds it.</summary>
  public static FakeNoteAuthorFinder Agent() => new FakeNoteAuthorFinder(new NoteAuthorDto("ian@example.com", true));

  /// <summary>The author it gives.</summary>
  public NoteAuthorDto Author { get; set; }

  /// <summary>Every code location path it was asked for, in order.</summary>
  public IReadOnlyList<string?> AskedFor => askedFor;

  /// <inheritdoc />
  public NoteAuthorDto AuthorFor(string? codeLocationPath)
  {
    askedFor.Add(codeLocationPath);
    return Author;
  }
}
