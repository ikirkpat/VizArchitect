using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing;

/// <summary>
/// Works out where a system's code artifacts are on this machine: in its system folder for This
/// system's files, or in this machine's code artifacts folder for it for This machine only. A This
/// machine only system that has no folder here yet is given a default one, recorded right away, so
/// the choice is never without a folder.
/// </summary>
public sealed class CodeArtifactsPlaces
{
  private const string NumberSeparator = "-";
  private const int FirstNumber = 2;

  private readonly ICodeArtifactsFolders folders;
  private readonly IDiskProbe disk;
  private readonly string root;

  /// <summary>
  /// Creates the places.
  /// </summary>
  /// <param name="folders">This machine's list of code artifacts folders.</param>
  /// <param name="disk">What's on this machine's disk, to keep a default folder off one in use.</param>
  /// <param name="root">The folder default code artifacts folders are made in.</param>
  public CodeArtifactsPlaces(ICodeArtifactsFolders folders, IDiskProbe disk, string root)
  {
    this.folders = folders;
    this.disk = disk;
    this.root = root;
  }

  /// <summary>
  /// Where a saved system's code artifacts are. For This machine only with no folder on this
  /// machine yet, a default one is picked and recorded.
  /// </summary>
  /// <param name="systemFolder">The system folder.</param>
  /// <param name="systemFile">The system file's full path, which the list is keyed by.</param>
  /// <param name="storage">Where the system's code artifacts are saved.</param>
  /// <param name="systemId">The system's ID, which a default folder is named after.</param>
  /// <exception cref="IOException">The list can't be read or written.</exception>
  public async Task<SystemPlaces> PlacesFor(string systemFolder, string systemFile, CodeArtifactsStorage storage, ItemId systemId)
  {
    if (storage == CodeArtifactsStorage.SystemFiles)
    {
      return SystemPlaces.Shared(systemFolder);
    }

    string? folder = await folders.Get(systemFile);
    if (folder is null)
    {
      folder = await ProposedFolderFor(systemId);
      await folders.Set(systemFile, folder);
    }

    return SystemPlaces.Apart(systemFolder, folder);
  }

  /// <summary>
  /// The folder named after a system's ID in the root folder: what a system never saved is shown
  /// as getting. Its first save adds a number if another system has it by then.
  /// </summary>
  public string DefaultFolderFor(ItemId systemId) => Path.Combine(root, systemId.Value);

  /// <summary>
  /// The default code artifacts folder for a system: named after its ID in the root folder, with
  /// <c>-2</c>, <c>-3</c>, … added while that name is on disk or in the list. Nothing is recorded.
  /// </summary>
  /// <exception cref="IOException">The list can't be read.</exception>
  public async Task<string> ProposedFolderFor(ItemId systemId)
  {
    IReadOnlyDictionary<string, string> listed = await folders.All();
    HashSet<string> taken = listed.Values
      .Select(Path.GetFullPath)
      .ToHashSet(StringComparer.Ordinal);

    string candidate = DefaultFolderFor(systemId);
    int number = FirstNumber;
    while (IsTaken(candidate, taken))
    {
      string name = systemId.Value + NumberSeparator + number;
      candidate = Path.Combine(root, name);
      number++;
    }

    return candidate;
  }

  /// <summary>
  /// Records a system's code artifacts folder on this machine.
  /// </summary>
  /// <exception cref="IOException">The list can't be read or written.</exception>
  public Task Remember(string systemFile, string folder) => folders.Set(systemFile, folder);

  /// <summary>
  /// Moves a system's entry to its system file's new path, after this machine renamed it.
  /// </summary>
  /// <exception cref="IOException">The list can't be read or written.</exception>
  public Task FollowRename(string oldSystemFile, string newSystemFile) => folders.Rename(oldSystemFile, newSystemFile);

  /// <summary>
  /// Drops a system's entry, once its code artifacts are no longer kept on this machine.
  /// </summary>
  /// <exception cref="IOException">The list can't be read or written.</exception>
  public Task Forget(string systemFile) => folders.Remove(systemFile);

  private bool IsTaken(string candidate, HashSet<string> taken)
  {
    string fullPath = Path.GetFullPath(candidate);
    return taken.Contains(fullPath) || disk.IsFolder(fullPath) || disk.IsFile(fullPath);
  }
}
