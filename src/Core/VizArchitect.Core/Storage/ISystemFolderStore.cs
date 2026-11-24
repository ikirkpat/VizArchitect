using VizArchitect.Core.Editing;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Reads and writes a system folder: <c>system.json</c> at its root and one file per item.
/// </summary>
public interface ISystemFolderStore
{
  /// <summary>
  /// Whether a new system can be saved in this folder: it must be empty or not exist yet.
  /// </summary>
  FolderCheck CheckFolder(string folderPath);

  /// <summary>
  /// Reads the system in this folder.
  /// </summary>
  Task<SoftwareSystem> Load(string folderPath);

  /// <summary>
  /// Writes the given item files from the system's current state, and deletes the others listed.
  /// </summary>
  Task Save(
    SoftwareSystem system,
    string folderPath,
    IReadOnlyCollection<ItemRef> filesToWrite,
    IReadOnlyCollection<ItemRef> filesToDelete);
}
