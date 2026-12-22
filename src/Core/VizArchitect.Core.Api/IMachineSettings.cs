namespace VizArchitect.Core.Api;

/// <summary>
/// Settings kept on this machine only, for every system: the code editor picked to open code in,
/// and the change list view mode last picked in the desktop.
/// They're never part of a system and never unsaved work; changes are written right away. No
/// system needs to be open.
/// </summary>
public interface IMachineSettings
{
  /// <summary>
  /// The code editor picked on this machine, or null if none has been.
  /// </summary>
  /// <exception cref="IOException">The settings file can't be read.</exception>
  Task<CodeEditorDto?> CodeEditor();

  /// <summary>
  /// Picks the code editor this machine opens code in.
  /// </summary>
  /// <param name="editor">The editor picked.</param>
  /// <exception cref="IOException">The settings file can't be read or written.</exception>
  /// <exception cref="UnauthorizedAccessException">The settings file can't be written.</exception>
  Task SetCodeEditor(CodeEditorDto editor);

  /// <summary>
  /// Whether the hint about picking a code editor has been shown on this machine.
  /// </summary>
  /// <exception cref="IOException">The settings file can't be read.</exception>
  Task<bool> HasShownEditorHint();

  /// <summary>
  /// Remembers that the hint about picking a code editor has been shown on this machine.
  /// </summary>
  /// <exception cref="IOException">The settings file can't be read or written.</exception>
  /// <exception cref="UnauthorizedAccessException">The settings file can't be written.</exception>
  Task MarkEditorHintShown();

  /// <summary>
  /// The change list view mode last picked on this machine, or null if none has been.
  /// </summary>
  /// <exception cref="IOException">The settings file can't be read.</exception>
  /// <exception cref="UnauthorizedAccessException">The settings file can't be read.</exception>
  Task<ChangeListViewMode?> ChangeListViewMode();

  /// <summary>
  /// Remembers the change list view mode last picked on this machine.
  /// </summary>
  /// <param name="mode">The mode picked.</param>
  /// <exception cref="IOException">The settings file can't be read or written.</exception>
  /// <exception cref="UnauthorizedAccessException">The settings file can't be written.</exception>
  Task SetChangeListViewMode(ChangeListViewMode mode);

  /// <summary>
  /// Every code artifacts folder this machine keeps, with its size and whether its system file is
  /// still there.
  /// </summary>
  /// <exception cref="IOException">This machine's list of code artifacts folders can't be read.</exception>
  Task<IReadOnlyList<CodeArtifactsFolderDto>> CodeArtifactsFolders();

  /// <summary>
  /// Deletes the code artifacts this machine keeps for a system, and drops it from the list. The
  /// code artifact files go, and the folder too if that empties it. For a system that's open here,
  /// use <see cref="IOpenSystem.DeleteMachineCodeArtifacts"/>, so it's read again.
  /// </summary>
  /// <param name="systemFile">The system file's full path, as <see cref="CodeArtifactsFolders"/> gives it.</param>
  /// <exception cref="EditLockedException">Another app holds that system's edit lock; nothing was deleted.</exception>
  /// <exception cref="IOException">A file can't be deleted, or the list can't be written; the entry stays.</exception>
  Task DeleteCodeArtifacts(string systemFile);
}
