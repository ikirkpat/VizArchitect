namespace VizArchitect.App.Desktop.Launching;

/// <summary>
/// A code editor the architect can pick on this machine, and how it's started. A command is the
/// program and its arguments, split at spaces outside double quotes; <c>{file}</c> is replaced by
/// the file's full path and <c>{line}</c> by the line.
/// </summary>
/// <param name="Id">The ID kept in this machine's settings, such as <c>vscode</c>.</param>
/// <param name="Name">The name shown in the Code Editor dialog.</param>
/// <param name="CommandWithLine">How it opens a file at a line; null for Other…, whose command the user types.</param>
/// <param name="CommandWithoutLine">How it opens a file with no line; null for Other….</param>
public sealed record KnownCodeEditor(string Id, string Name, string? CommandWithLine, string? CommandWithoutLine);
