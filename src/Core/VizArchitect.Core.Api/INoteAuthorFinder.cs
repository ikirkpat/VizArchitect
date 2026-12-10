namespace VizArchitect.Core.Api;

/// <summary>
/// Finds who is writing notes in this app. Each app implements it its own way and hands it to
/// Core at startup, so a future app can find its author differently.
/// </summary>
public interface INoteAuthorFinder
{
  /// <summary>
  /// The author of the notes this app writes. Never throws: when nothing better is found, it falls
  /// back to the computer login name.
  /// </summary>
  /// <param name="codeLocationPath">The full path of the code location in use, or null when there's none.</param>
  NoteAuthorDto AuthorFor(string? codeLocationPath);
}
