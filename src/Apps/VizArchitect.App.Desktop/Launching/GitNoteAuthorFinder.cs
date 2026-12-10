using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Launching;

/// <summary>
/// Finds the author of the notes this app writes: the git email of the repository holding the
/// code, then the person's general git email, then the computer login name. Every note from the
/// desktop app is a person's.
/// </summary>
public sealed class GitNoteAuthorFinder : INoteAuthorFinder
{
  private readonly IGitConfig git;

  /// <summary>
  /// Creates a finder that asks <paramref name="git"/>.
  /// </summary>
  public GitNoteAuthorFinder(IGitConfig git)
  {
    this.git = git;
  }

  /// <inheritdoc />
  public NoteAuthorDto AuthorFor(string? codeLocationPath)
  {
    string name = FirstEmailFound(codeLocationPath) ?? Environment.UserName;
    return new NoteAuthorDto(name, false);
  }

  // The repository's email when there's a code location, else the general one; null for neither.
  private string? FirstEmailFound(string? codeLocationPath)
  {
    try
    {
      if (codeLocationPath is not null && git.UserEmail(codeLocationPath) is string repoEmail)
      {
        return repoEmail;
      }

      return git.UserEmail(null);
    }
    catch (Exception)
    {
      return null;
    }
  }
}
