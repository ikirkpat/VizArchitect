using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing;

/// <summary>
/// Starts and opens systems, handing back an <see cref="OpenSystem"/> to work on.
/// </summary>
public sealed class SystemSessions
{
  /// <summary>How many times a folder is read while other apps keep saving to it.</summary>
  public const int MaxReads = 3;

  private readonly OpenSystemPorts ports;
  private readonly FrontEnd frontEnd;

  /// <summary>
  /// Creates the sessions.
  /// </summary>
  /// <param name="ports">What every open system reads, writes or waits on.</param>
  /// <param name="frontEnd">Which app this is, so the edit lock names it.</param>
  public SystemSessions(OpenSystemPorts ports, FrontEnd frontEnd)
  {
    this.ports = ports;
    this.frontEnd = frontEnd;
  }

  /// <summary>
  /// Whether a new system can be saved in this folder: it must be empty or not exist yet.
  /// </summary>
  public FolderCheck CheckFolder(string folderPath) => ports.Store.CheckFolder(folderPath);

  /// <summary>
  /// The full path of the folder's system file: its one <c>.vas</c> file.
  /// </summary>
  /// <exception cref="SystemFolderException">The folder isn't there, or holds none or several.</exception>
  public string SystemFileIn(string folderPath) => ports.Store.SystemFileIn(folderPath);

  /// <summary>
  /// The system's name, read from its system file alone, to show while the system opens.
  /// </summary>
  /// <exception cref="SystemFolderException">
  /// The file isn't its folder's system file, or it can't be read.
  /// </exception>
  /// <param name="systemFilePath">The system file.</param>
  public Task<string> SystemNameIn(string systemFilePath)
  {
    string folderPath = ports.Store.FolderOf(systemFilePath);
    return ports.Store.SystemNameIn(folderPath);
  }

  /// <summary>
  /// The system file a plan file names, and the plan it holds, read from the plan file alone.
  /// </summary>
  /// <exception cref="SystemFolderException">
  /// The file isn't a plan file, can't be read, or names no system file, or one that isn't there.
  /// </exception>
  /// <param name="planFilePath">The plan file.</param>
  public Task<SavedPlanFile> PlanFileOf(string planFilePath) => ports.Store.PlanFileOf(planFilePath);

  /// <summary>
  /// Starts a new system. Nothing is written: the whole system is unsaved work until its first save.
  /// </summary>
  /// <exception cref="DomainRuleException">The ID or name isn't allowed.</exception>
  public OpenSystem CreateNew(string idText, string name, string? description)
  {
    ItemId id = ItemId.Parse(idText);
    SoftwareSystem system = new SoftwareSystem(id, name, description);

    OpenSystem openSystem = new OpenSystem(system, null, ports, NewEditor(null));
    openSystem.Apply(new CreateSystemChange());
    return openSystem;
  }

  /// <summary>
  /// Opens the system a system file describes, with no unsaved work, kept by its folder from then
  /// on. If another app saves while it's being read, it's read again, so it's never seen half
  /// saved.
  /// </summary>
  /// <exception cref="SystemFolderException">
  /// The file isn't a <c>.vas</c> file, isn't there, isn't its folder's only one, or the folder
  /// can't be read.
  /// </exception>
  /// <param name="systemFilePath">The system file.</param>
  /// <param name="sessionId">The token of the command-line session to change it in, or null.</param>
  public async Task<OpenSystem> Open(string systemFilePath, string? sessionId = null)
  {
    string folderPath = ports.Store.FolderOf(systemFilePath);
    StampedSystem loaded = await LoadSteady(ports.Store, folderPath);
    MachineCodeLocation? machineCodeLocation = await ports.CodeLocationSettings.Get(folderPath);
    Editor editor = NewEditor(sessionId);
    return new OpenSystem(loaded.System, folderPath, ports, editor, machineCodeLocation, loaded.Stamp);
  }

  /// <summary>
  /// Starts an agent's command-line session: takes the system folder's edit lock for it, replacing a stale
  /// holder, and gives back its token. Commands run with the token change the system under the
  /// session's lock.
  /// </summary>
  /// <exception cref="SystemFolderException">
  /// The file isn't the system file of a system folder, or the folder can't be read.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock and is still working.</exception>
  /// <param name="systemFilePath">The system file.</param>
  public async Task<string> StartEditSession(string systemFilePath)
  {
    string folderPath = ports.Store.FolderOf(systemFilePath);
    await ports.Store.Load(folderPath);

    string token = Editor.NewId();
    EditLock editLock = NewEditLock(Editor.Session(token));
    editLock.StartSession(folderPath);
    return token;
  }

  /// <summary>
  /// Ends an agent's command-line session, letting go of its lock. A session whose lock is already
  /// gone has nothing to end.
  /// </summary>
  /// <exception cref="SystemFolderException">The file isn't the system file of a system folder.</exception>
  /// <exception cref="EditLockedException">Another app holds the lock now.</exception>
  /// <param name="systemFilePath">The system file.</param>
  /// <param name="sessionId">The session's token.</param>
  public void EndEditSession(string systemFilePath, string sessionId)
  {
    string folderPath = ports.Store.FolderOf(systemFilePath);
    EditLock editLock = NewEditLock(Editor.Session(sessionId));
    EditLockRecord? record = editLock.Read(folderPath);
    if (record is null)
    {
      return;
    }

    if (record.HolderId != sessionId)
    {
      throw EditLock.LockedBy(record);
    }

    editLock.Release(folderPath);
  }

  /// <summary>
  /// Reads the system in a folder, reading it again if the folder's stamp moved while it was read,
  /// up to <see cref="MaxReads"/> times. After that, the last read is kept.
  /// </summary>
  public static async Task<StampedSystem> LoadSteady(ISystemFolderStore store, string folderPath)
  {
    for (int read = 1; read < MaxReads; read++)
    {
      FolderStamp before = store.StampOf(folderPath);
      StampedSystem loaded = await LoadOnce(store, folderPath);
      if (before.Equals(loaded.Stamp))
      {
        return loaded;
      }
    }

    return await LoadOnce(store, folderPath);
  }

  private EditLock NewEditLock(Editor editor) => new EditLock(ports.EditLockStore, ports.Clock, editor);

  private Editor NewEditor(string? sessionId)
  {
    if (sessionId is not null)
    {
      return Editor.Session(sessionId);
    }

    if (frontEnd == FrontEnd.CommandLine)
    {
      return Editor.Command();
    }

    return Editor.Desktop();
  }

  private static async Task<StampedSystem> LoadOnce(ISystemFolderStore store, string folderPath)
  {
    SoftwareSystem system = await store.Load(folderPath);
    FolderStamp stamp = store.StampOf(folderPath);
    return new StampedSystem(system, stamp);
  }
}

