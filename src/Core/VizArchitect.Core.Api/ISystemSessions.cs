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
  /// Opens the system saved in a folder, with no unsaved work.
  /// </summary>
  /// <param name="folderPath">The system folder.</param>
  /// <param name="editorId">
  /// The token of the command-line session to change the system in, or null: the desktop, or one
  /// command-line change.
  /// </param>
  /// <exception cref="SystemFolderException">The folder isn't a system folder or can't be read.</exception>
  /// <exception cref="IOException">This machine's settings file can't be read.</exception>
  Task<IOpenSystem> Open(string folderPath, string? editorId);

  /// <summary>
  /// Starts an agent's command-line session: takes the system's edit lock for it, and gives back
  /// its token. Changes made with the token (see <see cref="Open"/>) keep the lock; it lapses after
  /// ten minutes with none.
  /// </summary>
  /// <exception cref="SystemFolderException">The folder isn't a system folder or can't be read.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock.</exception>
  /// <exception cref="IOException">The lock file can't be written.</exception>
  Task<string> StartEditSession(string folderPath);

  /// <summary>
  /// Ends an agent's command-line session, letting go of the edit lock.
  /// </summary>
  /// <exception cref="EditLockedException">Another app holds the edit lock, not this session.</exception>
  /// <exception cref="IOException">The lock file can't be deleted.</exception>
  void EndEditSession(string folderPath, string sessionId);
}
