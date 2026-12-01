namespace VizArchitect.Core.Api;

/// <summary>
/// The code editor picked on this machine. Core only keeps it; the app knows what each editor ID
/// means and how to start it.
/// </summary>
/// <param name="EditorId">Which editor, such as <c>vscode</c>, or the app's ID for one given by command.</param>
/// <param name="Command">For an editor given by command, the command the user typed; otherwise null.</param>
public sealed record CodeEditorDto(string EditorId, string? Command);
