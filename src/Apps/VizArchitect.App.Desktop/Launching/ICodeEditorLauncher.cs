using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Launching;

/// <summary>
/// Opens a file in the architect's code editor, as a separate program the app hands off to.
/// </summary>
public interface ICodeEditorLauncher
{
  /// <summary>
  /// Opens the spot's file, at its line when the editor can go to one.
  /// </summary>
  /// <param name="spot">Where the code is; its <see cref="CodeSpotDto.FilePath"/> must be set.</param>
  /// <param name="editor">The editor picked on this machine, or null for the computer's default app for the file.</param>
  /// <exception cref="IOException">The editor couldn't be started; the message says so, for the user.</exception>
  Task Open(CodeSpotDto spot, CodeEditorDto? editor);
}
