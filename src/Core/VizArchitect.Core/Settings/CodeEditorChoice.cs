namespace VizArchitect.Core.Settings;

/// <summary>
/// The code editor picked on this machine, kept as plain data.
/// </summary>
/// <param name="EditorId">Which editor, as the app names it.</param>
/// <param name="Command">For an editor given by command, the command the user typed; otherwise null.</param>
public sealed record CodeEditorChoice(string EditorId, string? Command);
