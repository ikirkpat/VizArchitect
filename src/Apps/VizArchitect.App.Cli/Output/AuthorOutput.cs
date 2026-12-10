namespace VizArchitect.App.Cli.Output;

/// <summary>
/// Who wrote a note.
/// </summary>
/// <param name="Name">The author's name: a git email, or the login name.</param>
/// <param name="IsAgent">Whether it was written through the command line (an agent) rather than the desktop app (a person).</param>
public sealed record AuthorOutput(string Name, bool IsAgent);
