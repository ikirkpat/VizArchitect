using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Editing;

/// <summary>
/// Every code artifacts folder this machine keeps, so a person can see how much room they take and
/// clear one. Clearing takes the system's edit lock while it runs when the system file is still
/// there, so no app is saving into the folder.
/// </summary>
public sealed class MachineCodeArtifacts
{
  private readonly ICodeArtifactsFolders folders;
  private readonly ISystemFolderStore store;
  private readonly IDiskProbe disk;
  private readonly EditLock editLock;

  /// <summary>
  /// Creates the list.
  /// </summary>
  /// <param name="folders">This machine's list of code artifacts folders.</param>
  /// <param name="store">Sizes and deletes code artifacts.</param>
  /// <param name="disk">Says whether each system file is still there.</param>
  /// <param name="lockStore">Where edit locks are kept.</param>
  /// <param name="clock">The time now, for the edit lock.</param>
  /// <param name="editor">Who is clearing, as the edit lock names them.</param>
  public MachineCodeArtifacts(
    ICodeArtifactsFolders folders,
    ISystemFolderStore store,
    IDiskProbe disk,
    IEditLockStore lockStore,
    IClock clock,
    Editor editor)
  {
    this.folders = folders;
    this.store = store;
    this.disk = disk;
    editLock = new EditLock(lockStore, clock, editor);
  }

  /// <summary>
  /// Every entry, with the size of its code artifacts and whether its system file is still there.
  /// </summary>
  /// <exception cref="IOException">The list can't be read.</exception>
  public async Task<IReadOnlyList<MachineCodeArtifactsEntry>> All()
  {
    IReadOnlyDictionary<string, string> listed = await folders.All();
    return listed
      .Select(entry => EntryOf(entry.Key, entry.Value))
      .ToList();
  }

  /// <summary>
  /// Deletes a system's code artifacts on this machine and drops its entry. A system with no entry
  /// has nothing to delete. If the folder can't be cleared, the entry stays.
  /// </summary>
  /// <param name="systemFile">The system file's full path, as the list has it.</param>
  /// <exception cref="EditLockedException">Another app holds the system's edit lock; nothing was deleted.</exception>
  /// <exception cref="IOException">The list can't be read or written, or a file can't be deleted.</exception>
  public async Task Delete(string systemFile)
  {
    string? folder = await folders.Get(systemFile);
    if (folder is null)
    {
      return;
    }

    if (!disk.IsFile(systemFile))
    {
      await DeleteEntry(systemFile, folder);
      return;
    }

    string systemFolder = store.FolderOf(systemFile);
    editLock.Take(systemFolder);
    try
    {
      await DeleteEntry(systemFile, folder);
    }
    finally
    {
      editLock.Release(systemFolder);
    }
  }

  private MachineCodeArtifactsEntry EntryOf(string systemFile, string folder)
  {
    long size = store.CodeArtifactsSize(folder);
    bool isFound = disk.IsFile(systemFile);
    return new MachineCodeArtifactsEntry(systemFile, folder, size, isFound);
  }

  private async Task DeleteEntry(string systemFile, string folder)
  {
    store.DeleteCodeArtifacts(folder);
    await folders.Remove(systemFile);
  }
}
