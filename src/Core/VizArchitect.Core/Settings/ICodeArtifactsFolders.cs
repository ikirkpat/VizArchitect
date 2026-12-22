namespace VizArchitect.Core.Settings;

/// <summary>
/// This machine's list of code artifacts folders: for each system set to This machine only, the
/// folder holding its code artifacts here, matched to the system by its system file's full path.
/// Kept outside every system folder and never shared; changes are written right away.
/// </summary>
public interface ICodeArtifactsFolders
{
  /// <summary>
  /// The code artifacts folder of the system with this system file, or null if this machine has
  /// none for it.
  /// </summary>
  /// <param name="systemFilePath">The system file's full path.</param>
  /// <exception cref="IOException">The list file can't be read.</exception>
  Task<string?> Get(string systemFilePath);

  /// <summary>
  /// Every entry: each system file's full path, with its code artifacts folder.
  /// </summary>
  /// <exception cref="IOException">The list file can't be read.</exception>
  Task<IReadOnlyDictionary<string, string>> All();

  /// <summary>
  /// Records a system's code artifacts folder, replacing any it had.
  /// </summary>
  /// <param name="systemFilePath">The system file's full path.</param>
  /// <param name="folder">The code artifacts folder's full path.</param>
  /// <exception cref="IOException">The list file can't be read or written.</exception>
  Task Set(string systemFilePath, string folder);

  /// <summary>
  /// Moves a system's entry to its system file's new path. Does nothing if it has none.
  /// </summary>
  /// <param name="oldSystemFilePath">The system file's full path before.</param>
  /// <param name="newSystemFilePath">The system file's full path now.</param>
  /// <exception cref="IOException">The list file can't be read or written.</exception>
  Task Rename(string oldSystemFilePath, string newSystemFilePath);

  /// <summary>
  /// Drops a system's entry. Does nothing if it has none.
  /// </summary>
  /// <param name="systemFilePath">The system file's full path.</param>
  /// <exception cref="IOException">The list file can't be read or written.</exception>
  Task Remove(string systemFilePath);
}
