using VizArchitect.App.Desktop.Launching;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Tests.Launching;

public class GitNoteAuthorFinderTests
{
  private const string CodeLocation = "/home/ian/shop";

  [Fact]
  public void AuthorFor_RepoHasEmail_UsesItAsPerson()
  {
    // Given
    ScriptedGitConfig git = new ScriptedGitConfig(repoEmail: "repo@example.com", globalEmail: "global@example.com");
    GitNoteAuthorFinder finder = new GitNoteAuthorFinder(git);

    // When
    NoteAuthorDto author = finder.AuthorFor(CodeLocation);

    // Then
    Assert.Equal(new NoteAuthorDto("repo@example.com", false), author);
  }

  [Fact]
  public void AuthorFor_NoRepoEmail_UsesGlobalEmail()
  {
    // Given
    ScriptedGitConfig git = new ScriptedGitConfig(repoEmail: null, globalEmail: "global@example.com");
    GitNoteAuthorFinder finder = new GitNoteAuthorFinder(git);

    // When
    NoteAuthorDto author = finder.AuthorFor(CodeLocation);

    // Then
    Assert.Equal(new NoteAuthorDto("global@example.com", false), author);
  }

  [Fact]
  public void AuthorFor_NoCodeLocation_AsksGlobalOnly()
  {
    // Given
    ScriptedGitConfig git = new ScriptedGitConfig(repoEmail: "repo@example.com", globalEmail: "global@example.com");
    GitNoteAuthorFinder finder = new GitNoteAuthorFinder(git);

    // When
    NoteAuthorDto author = finder.AuthorFor(null);

    // Then
    Assert.Equal(new NoteAuthorDto("global@example.com", false), author);
    Assert.Equal(new string?[] { null }, git.AskedFolders);
  }

  [Fact]
  public void AuthorFor_NoEmailAnywhere_UsesLoginName()
  {
    // Given
    ScriptedGitConfig git = new ScriptedGitConfig(repoEmail: null, globalEmail: null);
    GitNoteAuthorFinder finder = new GitNoteAuthorFinder(git);

    // When
    NoteAuthorDto author = finder.AuthorFor(CodeLocation);

    // Then
    Assert.Equal(new NoteAuthorDto(Environment.UserName, false), author);
  }

  [Fact]
  public void AuthorFor_GitThrows_UsesLoginName()
  {
    // Given
    ScriptedGitConfig git = new ScriptedGitConfig(repoEmail: null, globalEmail: null, isBroken: true);
    GitNoteAuthorFinder finder = new GitNoteAuthorFinder(git);

    // When
    NoteAuthorDto author = finder.AuthorFor(CodeLocation);

    // Then
    Assert.Equal(new NoteAuthorDto(Environment.UserName, false), author);
  }

  // Answers each folder's email from the test's script; a null folder is the global setting.
  private sealed class ScriptedGitConfig : IGitConfig
  {
    private readonly string? repoEmail;
    private readonly string? globalEmail;
    private readonly bool isBroken;
    private readonly List<string?> askedFolders = new List<string?>();

    public ScriptedGitConfig(string? repoEmail, string? globalEmail, bool isBroken = false)
    {
      this.repoEmail = repoEmail;
      this.globalEmail = globalEmail;
      this.isBroken = isBroken;
    }

    public IReadOnlyList<string?> AskedFolders => askedFolders;

    public string? UserEmail(string? folder)
    {
      askedFolders.Add(folder);
      if (isBroken)
      {
        throw new InvalidOperationException("git broke");
      }

      return folder is null ? globalEmail : repoEmail;
    }
  }
}
