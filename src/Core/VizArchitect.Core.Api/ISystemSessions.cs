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
  /// <exception cref="SystemFolderException">The folder isn't a system folder or can't be read.</exception>
  /// <exception cref="IOException">This machine's settings file can't be read.</exception>
  Task<IOpenSystem> Open(string folderPath);
}
