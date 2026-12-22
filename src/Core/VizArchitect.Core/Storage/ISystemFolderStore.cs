using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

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
  /// The system's ID and where its code artifacts are saved, read from the folder's system file
  /// alone, so its code artifacts folder can be worked out before the system is read. A system file
  /// saved before the choice existed is This system's files.
  /// </summary>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">
  /// The folder has no system file or several, or its system file can't be read.
  /// </exception>
  Task<CodeArtifactsChoice> CodeArtifactsChoiceIn(string folderPath);

  /// <summary>
  /// Whether a folder holds code artifacts, and which system they were saved for. A folder that
  /// isn't there holds nothing.
  /// </summary>
  /// <param name="folderPath">The folder.</param>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">Its <c>code-artifacts.json</c> can't be read.</exception>
  Task<CodeArtifactsHeld> CodeArtifactsHeldIn(string folderPath);

  /// <summary>
  /// The size in bytes of the code artifact files in a folder; 0 if it isn't there.
  /// </summary>
  /// <param name="folderPath">The folder.</param>
  long CodeArtifactsSize(string folderPath);

  /// <summary>
  /// Moves the code, flows, external package and package group files from one folder to another,
  /// replacing any already there. The old folder's <c>code-artifacts.json</c> is deleted rather
  /// than moved, since the next save writes the time where it belongs, and the old folder is
  /// removed if that leaves it empty.
  /// </summary>
  /// <param name="fromFolder">The folder they're in now.</param>
  /// <param name="toFolder">The folder they go to; made if it isn't there.</param>
  /// <exception cref="IOException">A file can't be moved; those moved already stay moved.</exception>
  void MoveCodeArtifacts(string fromFolder, string toFolder);

  /// <summary>
  /// Deletes the code artifact files in a folder, leaving any other file, and removes the folder
  /// if that leaves it empty. A folder that isn't there has nothing to delete.
  /// </summary>
  /// <param name="folderPath">The folder.</param>
  /// <exception cref="IOException">A file can't be deleted.</exception>
  void DeleteCodeArtifacts(string folderPath);

  /// <summary>
  /// The system file a plan file names, whether it's there, and the plan it holds, read from the
  /// plan file alone.
  /// </summary>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">
  /// The file isn't a <c>.vap</c> file, can't be read, or names no system file.
  /// </exception>
  Task<SavedPlanFile> PlanFileOf(string planFilePath);

  /// <summary>
  /// Reads the plan in a plan file anywhere, with its place set to that file.
  /// </summary>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">
  /// The file isn't a <c>.vap</c> file, isn't there, or can't be read.
  /// </exception>
  Task<Plan> LoadPlanFile(string planFilePath);

  /// <summary>
  /// Copies a plan file to <paramref name="targetPlanFile"/>, making its folder if needed. The copy
  /// keeps the plan's ID and everything in it, and names the same system file as the source, by its
  /// path from the copy's folder. The source isn't changed.
  /// </summary>
  /// <exception cref="VizArchitect.Domain.Common.DomainRuleException">
  /// A file is already at the target and <paramref name="overwrite"/> is false.
  /// </exception>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">
  /// The source isn't a <c>.vap</c> file, isn't there, can't be read, or names no system file.
  /// </exception>
  Task CopyPlanFile(string sourcePlanFile, string targetPlanFile, bool overwrite);

  /// <summary>
  /// The ID of the plan in each plan file in a plans folder, by the file's full path. A folder
  /// that isn't there has none.
  /// </summary>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">A plan file can't be read.</exception>
  Task<IReadOnlyDictionary<string, ItemId>> PlanIdsIn(string plansFolder);

  /// <summary>
  /// What the system folder's files, its code artifacts folder's files when that's apart, and
  /// <paramref name="planFiles"/> (plan files outside the folder) look like now, leaving out the
  /// edit lock file and half-written files, so another app's save can be noticed. A folder that
  /// isn't there adds nothing, and nor does a plan file that isn't there.
  /// </summary>
  FolderStamp StampOf(SystemPlaces places, IReadOnlyCollection<string> planFiles);

  /// <summary>
  /// Reads the system in its system folder, with its code artifacts from its code artifacts folder.
  /// </summary>
  Task<SoftwareSystem> Load(SystemPlaces places);

  /// <summary>
  /// Writes the given item files from the system's current state, and deletes the others listed,
  /// each in the folder it's kept in. Writing the system's file names it after the system's ID and
  /// then deletes any other <c>.vas</c> file in the system folder, so a new ID renames it; every
  /// plan file is then rewritten to name the renamed file.
  /// </summary>
  Task Save(
    SoftwareSystem system,
    SystemPlaces places,
    IReadOnlyCollection<ItemRef> filesToWrite,
    IReadOnlyCollection<ItemRef> filesToDelete);
}
