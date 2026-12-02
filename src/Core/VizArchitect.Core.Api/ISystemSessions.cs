using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Starts and opens systems, and checks where a new one can be saved.
/// </summary>
public interface ISystemSessions
{
  /// <summary>
  /// Whether a new system can be saved in this folder: it must be empty or not exist yet.
  /// </summary>
  FolderCheckDto CheckFolder(string folderPath);

  /// <summary>
  /// Starts a new system. Nothing is written: the whole system is unsaved work until its first save.
  /// </summary>
  /// <exception cref="DomainRuleException">The ID or name isn't allowed.</exception>
  IOpenSystem CreateNew(string idText, string name, string? description);

  /// <summary>
  /// The full path of a folder's system file: its one <c>.vas</c> file, whatever its name.
  /// </summary>
  /// <exception cref="SystemFolderException">The folder isn't there, or holds no <c>.vas</c> file or more than one.</exception>
  string SystemFileIn(string folderPath);

  /// <summary>
  /// The system's name, read from its system file alone: quick, for a screen to show while the
  /// system opens.
  /// </summary>
  /// <param name="systemFilePath">The system file.</param>
  /// <exception cref="SystemFolderException">
  /// The file isn't a <c>.vas</c> file, isn't there, has another <c>.vas</c> file beside it, or
  /// can't be read.
  /// </exception>
  /// <exception cref="IOException">The file can't be read from disk.</exception>
  Task<string> SystemNameIn(string systemFilePath);

  /// <summary>
  /// The system file a plan file belongs to, and the plan it holds, read from the plan file alone.
  /// </summary>
  /// <param name="planFilePath">The plan file: a <c>.vap</c> file in a system folder's <c>plans</c> folder.</param>
  /// <exception cref="SystemFolderException">
  /// The file isn't a <c>.vap</c> file, isn't there, can't be read, or names no system file, or one
  /// that isn't there.
  /// </exception>
  /// <exception cref="IOException">The file can't be read from disk.</exception>
  Task<PlanFileDto> PlanFileOf(string planFilePath);

  /// <summary>
  /// Opens the system a system file describes, with no unsaved work. Its folder is the system
  /// folder.
  /// </summary>
  /// <param name="systemFilePath">The system file: the system folder's one <c>.vas</c> file.</param>
  /// <param name="editorId">
  /// The token of the command-line session to change the system in, or null: the desktop, or one
  /// command-line change.
  /// </param>
  /// <exception cref="SystemFolderException">
  /// The file isn't a <c>.vas</c> file, isn't there, has another <c>.vas</c> file beside it, or its
  /// folder can't be read.
  /// </exception>
  /// <exception cref="IOException">This machine's settings file can't be read.</exception>
  Task<IOpenSystem> Open(string systemFilePath, string? editorId);

  /// <summary>
  /// Starts an agent's command-line session: takes the system's edit lock for it, and gives back
  /// its token. Changes made with the token (see <see cref="Open"/>) keep the lock; it lapses after
  /// ten minutes with none.
  /// </summary>
  /// <param name="systemFilePath">The system file.</param>
  /// <exception cref="SystemFolderException">The file isn't a system folder's system file, or the folder can't be read.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock.</exception>
  /// <exception cref="IOException">The lock file can't be written.</exception>
  Task<string> StartEditSession(string systemFilePath);

  /// <summary>
  /// Ends an agent's command-line session, letting go of the edit lock.
  /// </summary>
  /// <param name="systemFilePath">The system file.</param>
  /// <param name="sessionId">The session's token.</param>
  /// <exception cref="SystemFolderException">The file isn't a system folder's system file.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock, not this session.</exception>
  /// <exception cref="IOException">The lock file can't be deleted.</exception>
  void EndEditSession(string systemFilePath, string sessionId);
}
