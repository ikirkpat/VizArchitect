namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One note of a thread.
/// </summary>
/// <param name="Id">The note's ID, which <c>comment edit</c> and <c>comment remove</c> take.</param>
/// <param name="Author">Who wrote it.</param>
/// <param name="WrittenAt">When it was written.</param>
/// <param name="EditedAt">When it was last edited; left out when never.</param>
/// <param name="Text">Its Markdown text.</param>
public sealed record NoteOutput(string Id, AuthorOutput Author, DateTimeOffset WrittenAt, DateTimeOffset? EditedAt, string Text);
