namespace VizArchitect.App.Cli.Running;

/// <summary>
/// What every command needs to know about how it was called.
/// </summary>
/// <param name="FolderPath">The system folder named with <c>--folder</c>, or null for the current folder.</param>
/// <param name="IsText">Whether to print readable text instead of JSON.</param>
/// <param name="Output">Where to print the answer.</param>
/// <param name="SessionId">The token of the session a change runs in, or null for none.</param>
public sealed record CommandCall(string? FolderPath, bool IsText, TextWriter Output, string? SessionId = null);
