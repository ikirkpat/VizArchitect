using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Reads and writes a system folder: its system file, <c>&lt;system-id&gt;.vas</c>, at its root and one file per item.
/// </summary>
public interface ISystemFolderStore
{
  /// <summary>
  /// Whether a new system can be saved in this folder: it must be empty or not exist yet.
  /// </summary>
  FolderCheck CheckFolder(string folderPath);

  /// <summary>
  /// The full path of the folder's system file: its one <c>.vas</c> file at the top, whatever its
  /// name.
  /// </summary>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">
  /// The folder isn't there, or holds no <c>.vas</c> file, or more than one.
  /// </exception>
  string SystemFileIn(string folderPath);

  /// <summary>
  /// The system folder a system file is in: the file must end in <c>.vas</c>, be there, and be
  /// its folder's only <c>.vas</c> file.
  /// </summary>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">
  /// The file isn't a <c>.vas</c> file, isn't there, or has another <c>.vas</c> file beside it.
  /// </exception>
  string FolderOf(string systemFilePath);

  /// <summary>
  /// The system's name, read from the folder's system file alone, so a front end can show it while
  /// the whole folder is read.
  /// </summary>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">
  /// The folder has no system file or several, or its system file can't be read.
  /// </exception>
  Task<string> SystemNameIn(string folderPath);

  /// <summary>
  /// The system file a plan file names, and the plan it holds, read from the plan file alone.
  /// </summary>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">
  /// The file isn't a <c>.vap</c> file, can't be read, or names no system file, or one that isn't
  /// there.
  /// </exception>
  Task<SavedPlanFile> PlanFileOf(string planFilePath);

  /// <summary>
  /// What the folder's files look like now, leaving out the edit lock file and half-written
  /// files, so another app's save can be noticed. A folder that isn't there has the empty stamp.
  /// </summary>
  FolderStamp StampOf(string folderPath);

  /// <summary>
  /// Reads the system in this folder.
  /// </summary>
  Task<SoftwareSystem> Load(string folderPath);

  /// <summary>
  /// Writes the given item files from the system's current state, and deletes the others listed.
  /// Writing the system's file names it after the system's ID and then deletes any other
  /// <c>.vas</c> file in the folder, so a new ID renames it; every plan file is then rewritten to
  /// name the renamed file.
  /// </summary>
  Task Save(
    SoftwareSystem system,
    string folderPath,
    IReadOnlyCollection<ItemRef> filesToWrite,
    IReadOnlyCollection<ItemRef> filesToDelete);
}
