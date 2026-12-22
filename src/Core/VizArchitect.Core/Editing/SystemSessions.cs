using VizArchitect.Core.Api;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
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
  /// Copies a plan file. The copy keeps the plan's ID and still names the source's system file; it
  /// joins that system's recent plans unless it's in its plans folder. No system is opened and no
  /// edit lock is taken.
  /// </summary>
  /// <param name="sourcePlanFile">The plan file to copy.</param>
  /// <param name="target">A <c>.vap</c> file, or a folder to put <c>&lt;plan id&gt;.vap</c> in.</param>
  /// <param name="overwrite">Whether a file already at the target is replaced.</param>
  /// <exception cref="DomainRuleException">
  /// A file is already there and <paramref name="overwrite"/> is false, or the target is in the
  /// system's plans folder, where another plan file has the same ID.
  /// </exception>
  /// <exception cref="SystemFolderException">The source can't be read.</exception>
  public async Task CopyPlan(string sourcePlanFile, string target, bool overwrite)
  {
    SavedPlanFile source = await ports.Store.PlanFileOf(sourcePlanFile);
    string targetFile = Path.GetFullPath(PlanFileFormat.FileFor(target, source.PlanId));
    string systemFolder = ports.Store.FolderOf(source.SystemFilePath);
    string plansFolder = Path.GetFullPath(Path.Combine(systemFolder, PlanPlace.PlansFolderName));
    bool isInPlansFolder = Path.GetDirectoryName(targetFile) == plansFolder;
    if (isInPlansFolder)
    {
      await RequireIdIsFreeIn(plansFolder, source.PlanId, targetFile);
    }

    await ports.Store.CopyPlanFile(sourcePlanFile, targetFile, overwrite);
    if (!isInPlansFolder)
    {
      await ports.RecentPlans.Note(source.SystemFilePath, targetFile);
    }
  }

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
    StampedSystem loaded = await LoadSteady(ports.Store, ports.RecentPlans, ports.CodeArtifactsPlaces, folderPath, Array.Empty<string>());
    MachineCodeLocation? machineCodeLocation = await ports.CodeLocationSettings.Get(folderPath);
    Editor editor = NewEditor(sessionId);
    string? artifactsFolder = loaded.Places.IsShared ? null : loaded.Places.ArtifactsFolder;
    return new OpenSystem(loaded.System, folderPath, ports, editor, machineCodeLocation, loaded.Stamp, artifactsFolder);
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
    SystemPlaces places = await PlacesIn(ports.Store, ports.CodeArtifactsPlaces, folderPath);
    await ports.Store.Load(places);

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
  /// Where a saved system's files are: its system folder, and where its system file says its code
  /// artifacts are. A This machine only system with no code artifacts folder on this machine yet is
  /// given its default one, recorded right away.
  /// </summary>
  /// <exception cref="SystemFolderException">The folder's system file can't be read.</exception>
  /// <exception cref="IOException">This machine's list of code artifacts folders can't be read or written.</exception>
  public static async Task<SystemPlaces> PlacesIn(ISystemFolderStore store, CodeArtifactsPlaces codeArtifactsPlaces, string systemFolder)
  {
    CodeArtifactsChoice choice = await store.CodeArtifactsChoiceIn(systemFolder);
    string systemFile = store.SystemFileIn(systemFolder);
    return await codeArtifactsPlaces.PlacesFor(systemFolder, systemFile, choice.Storage, choice.SystemId);
  }

  /// <summary>
  /// Reads the system in a system folder and wherever its code artifacts are, reading it again if
  /// their stamp moved while it was read, up to <see cref="MaxReads"/> times. After that, the last
  /// read is kept. The places are worked out again on each read, so a choice another app saved is
  /// followed. This machine's recent plans for it are then added after the plans folder's, newest
  /// first; one that can't be read is taken off the recent list. The stamp also covers
  /// <paramref name="planFiles"/>, the plan files outside the folder that the caller watches.
  /// </summary>
  public static async Task<StampedSystem> LoadSteady(
    ISystemFolderStore store,
    IRecentPlans recentPlans,
    CodeArtifactsPlaces codeArtifactsPlaces,
    string systemFolder,
    IReadOnlyCollection<string> planFiles)
  {
    StampedSystem loaded = await LoadSteadyFolder(store, codeArtifactsPlaces, systemFolder, planFiles);
    await AttachRecentPlans(store, recentPlans, systemFolder, loaded.System);
    return loaded;
  }

  private static async Task<StampedSystem> LoadSteadyFolder(
    ISystemFolderStore store,
    CodeArtifactsPlaces codeArtifactsPlaces,
    string systemFolder,
    IReadOnlyCollection<string> planFiles)
  {
    for (int read = 1; read < MaxReads; read++)
    {
      SystemPlaces places = await PlacesIn(store, codeArtifactsPlaces, systemFolder);
      FolderStamp before = store.StampOf(places, planFiles);
      StampedSystem loaded = await LoadOnce(store, places, planFiles);
      if (before.Equals(loaded.Stamp))
      {
        return loaded;
      }
    }

    SystemPlaces lastPlaces = await PlacesIn(store, codeArtifactsPlaces, systemFolder);
    return await LoadOnce(store, lastPlaces, planFiles);
  }

  // A recent plan is a file outside the plans folder; one listed already is left as it is.
  private static async Task AttachRecentPlans(ISystemFolderStore store, IRecentPlans recentPlans, string folderPath, SoftwareSystem system)
  {
    string systemFilePath = store.SystemFileIn(folderPath);
    IReadOnlyList<string> planFiles = await recentPlans.For(systemFilePath);
    foreach (string planFile in planFiles)
    {
      PlanPlace place = PlanPlace.AtFile(planFile);
      if (system.HasPlanAt(place))
      {
        continue;
      }

      try
      {
        Plan plan = await store.LoadPlanFile(planFile);
        system.AttachPlan(plan);
      }
      catch (Exception exception) when (exception is SystemFolderException or DomainRuleException or IOException or UnauthorizedAccessException)
      {
        await recentPlans.Forget(systemFilePath, planFile);
      }
    }
  }

  // Plan IDs are unique in a plans folder. The file being replaced doesn't count: an overwrite
  // takes its place.
  private async Task RequireIdIsFreeIn(string plansFolder, ItemId planId, string targetFile)
  {
    IReadOnlyDictionary<string, ItemId> planIds = await ports.Store.PlanIdsIn(plansFolder);
    string? sameId = planIds
      .Where(planFile => planFile.Value == planId && planFile.Key != targetFile)
      .Select(planFile => planFile.Key)
      .FirstOrDefault();
    if (sameId is null)
    {
      return;
    }

    PlanPlace taken = PlanPlace.InPlansFolder(Path.GetFileName(sameId));
    throw new DomainRuleException(string.Format(SoftwareSystem.PlanIdTakenReasonFormat, planId, taken));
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

  private static async Task<StampedSystem> LoadOnce(
    ISystemFolderStore store,
    SystemPlaces places,
    IReadOnlyCollection<string> planFiles)
  {
    SoftwareSystem system = await store.Load(places);
    FolderStamp stamp = store.StampOf(places, planFiles);
    return new StampedSystem(system, stamp, places);
  }
}

