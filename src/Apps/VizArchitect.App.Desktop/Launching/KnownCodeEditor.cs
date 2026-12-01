namespace VizArchitect.App.Desktop.Launching;

/// <summary>
/// A code editor the architect can pick on this machine.
/// </summary>
/// <param name="Id">The ID kept in this machine's settings, such as <c>vscode</c>.</param>
/// <param name="Name">The name shown in the Code Editor dialog.</param>
public sealed record KnownCodeEditor(string Id, string Name);
