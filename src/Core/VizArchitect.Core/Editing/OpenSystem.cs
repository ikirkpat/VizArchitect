using VizArchitect.Core.Api;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing;

/// <summary>
/// The system open in the app. Holds the system with every change already applied, plus the list
/// of changes made since the last save. Every change to the system goes through here, one at a
/// time through <see cref="Writes"/>, on whatever thread it's made: events are raised on that
/// thread, and <c>OpenSystemApi</c> passes them on to the thread that opened the system.
/// </summary>
public sealed class OpenSystem
{
  /// <summary>Why a never-saved system's code location can't be shared yet.</summary>
  public const string SaveBeforeSharingReason =
    "Save the system first, so its code location can be shared relative to its folder.";

  /// <summary>Why the open system has no code artifacts on this machine to delete.</summary>
  public const string NoMachineCodeArtifactsReason =
    "This system's code artifacts aren't kept on this machine only, or it hasn't been saved.";

  /// <summary>Why code artifacts can't be deleted while there's unsaved work.</summary>
  public const string SaveBeforeClearingReason =
    "Save or discard the unsaved changes first: the system is read again after its code artifacts are deleted.";

  /// <summary>Why a code path can't be set yet.</summary>
  public const string SetCodeLocationFirstReason =
    "Set the system's code location before setting a code path.";

  /// <summary>How often a held edit lock is refreshed while there's work it protects.</summary>
  public const int HeartbeatSeconds = 30;

  /// <summary>Why a second generation run can't start while one is running.</summary>
  public const string AlreadyGeneratingReason = "Code is already being generated. Wait for it to finish.";

  private readonly List<ISystemChange> pendingChanges = new List<ISystemChange>();
  private readonly HashSet<BuildUnitKey> markedNew = new HashSet<BuildUnitKey>();
  private readonly ISystemFolderStore store;
  private readonly IRecentPlans recentPlans;
  private readonly CodeArtifactsPlaces codeArtifactsPlaces;
  private readonly ICodeLocationSettings codeLocationSettings;
  private readonly EditLock editLock;
  private readonly IFolderWatcher folderWatcher;
  private readonly SynchronizationContext? ownerContext;
  private readonly WriteGate writes = new WriteGate();
  private readonly IDisposable heartbeat;
  private readonly SignatureRule signature;
  private IDisposable? folderWatch;
  private IDisposable? artifactsWatch;
  private string? watchedArtifactsFolder;
  private IDisposable? planFileWatch;
  private string? watchedPlanFile;
  private readonly IDisposable? settingsWatch;
  private bool isClosed;
  private (string File, string? Part)? planPartSeen;
  private MachineCodeLocation? machineCodeLocation;
  private bool isMachineCodeLocationHeld;

  /// <summary>
  /// Opens a system.
  /// </summary>
  /// <param name="system">The system as it is now.</param>
  /// <param name="folderPath">Its system folder, or null if it has never been saved.</param>
  /// <param name="ports">What it reads, writes or waits on.</param>
  /// <param name="editor">Who is changing it, as the edit lock names them.</param>
  /// <param name="machineCodeLocation">What this machine remembers for the system, if anything.</param>
  /// <param name="loadedStamp">The folder's stamp when the system was read from it, if it was.</param>
  /// <param name="artifactsFolder">
  /// The code artifacts folder on this machine it was read with, or null when its code artifacts are
  /// in its system folder (or it has never been saved).
  /// </param>
  public OpenSystem(
    SoftwareSystem system,
    string? folderPath,
    OpenSystemPorts ports,
    Editor editor,
    MachineCodeLocation? machineCodeLocation = null,
    FolderStamp? loadedStamp = null,
    string? artifactsFolder = null)
  {
    System = system;
    Places = PlacesOf(folderPath, artifactsFolder);
    store = ports.Store;
    recentPlans = ports.RecentPlans;
    codeArtifactsPlaces = ports.CodeArtifactsPlaces;
    codeLocationSettings = ports.CodeLocationSettings;
    Clock = ports.Clock;
    editLock = new EditLock(ports.EditLockStore, ports.Clock, editor);
    folderWatcher = ports.FolderWatcher;
    signature = SignatureRule.For(ports.PlanningHelp);
    this.machineCodeLocation = machineCodeLocation;
    LoadedStamp = loadedStamp;
    ownerContext = SynchronizationContext.Current;
    Notes = new PlanNotes(ports.NoteStore, ports.NoteAuthorFinder, ports.Clock, () => CodeLocation, KeepStampAcross);
    ReadLock();
    UpdateWatches();

    TimeSpan interval = TimeSpan.FromSeconds(HeartbeatSeconds);
    heartbeat = ports.Heartbeat.Start(interval, () => InBackground(Beat));

    if (ports.SettingsFolderPath is not null)
    {
      settingsWatch = folderWatcher.Watch(ports.SettingsFolderPath, () => InBackground(OnSettingsTouched));
    }
  }

  /// <summary>
  /// Raised after anything about the open system changes, so screens can reload. Its details name
  /// the change just applied, if any.
  /// </summary>
  public event EventHandler<SystemChangedEventArgs>? Changed;

  /// <summary>
  /// Raised after the system was read again because another app saved to its folder, just after
  /// <see cref="Changed"/>, on the thread the reload ran on.
  /// </summary>
  public event EventHandler? FolderChanged;

  /// <summary>
  /// Lets one write run at a time. Every change, save and reload goes through it, from whatever
  /// thread it runs on, so writes can run in the background while screens read snapshots.
  /// </summary>
  public WriteGate Writes => writes;

  /// <summary>
  /// Who is changing the system, as the edit lock names them.
  /// </summary>
  public Editor Editor => editLock.Editor;

  /// <summary>
  /// The folder's edit lock record as last read, or null when nobody holds it (or the system has
  /// never been saved).
  /// </summary>
  public EditLockRecord? LockRecord { get; private set; }

  /// <summary>
  /// Whether this open system can change the system: no other app that's still working holds the
  /// edit lock.
  /// </summary>
  public bool CanEdit => !editLock.IsHeldByOther(LockRecord);

  /// <summary>
  /// The system, with every pending change already applied.
  /// </summary>
  public SoftwareSystem System { get; private set; }

  /// <summary>
  /// The system folder, or null if the system has never been saved.
  /// </summary>
  public string? FolderPath => Places?.SystemFolder;

  /// <summary>
  /// The system folder and the folder its code artifacts are in, or null if the system has never
  /// been saved.
  /// </summary>
  public SystemPlaces? Places { get; private set; }

  /// <summary>
  /// The folder's stamp as of the last time the system was read from it or saved to it, or null
  /// for a system never saved.
  /// </summary>
  public FolderStamp? LoadedStamp { get; private set; }

  /// <summary>
  /// The changes made since the last save, oldest first.
  /// </summary>
  public IReadOnlyList<ISystemChange> PendingChanges => pendingChanges;

  /// <summary>
  /// Whether there is work that hasn't been saved.
  /// </summary>
  public bool HasUnsavedChanges => pendingChanges.Count > 0;

  /// <summary>
  /// Tells the time, for the edit lock and for when plans are started and changed.
  /// </summary>
  public IClock Clock { get; }

  /// <summary>
  /// Where the file of the plan open now is, or null when the actual state is shown. Session state;
  /// never saved.
  /// </summary>
  public PlanPlace? OpenPlanPlace { get; private set; }

  /// <summary>
  /// The ID of the plan open now, or null when the actual state is shown.
  /// </summary>
  public ItemId? OpenPlanId => OpenPlanPlace is null ? null : System.PlanAt(OpenPlanPlace).Id;

  /// <summary>
  /// The system as the open plan has it, rebuilt whenever the system changes or is read again;
  /// null with no plan open. Never saved.
  /// </summary>
  public PlannedSystem? PlannedView { get; private set; }

  /// <summary>
  /// The open plan's threads, written through their own path: no edit lock, no unsaved work, and
  /// <see cref="PlanNotes.NotesChanged"/> rather than <see cref="Changed"/>.
  /// </summary>
  public PlanNotes Notes { get; }

  /// <summary>
  /// Whether code is being generated now. Never saved.
  /// </summary>
  public bool IsGenerating { get; private set; }

  /// <summary>
  /// The build units generating added or read along the way (not the ones the user asked for),
  /// marked "new" until the system is closed. Never saved.
  /// </summary>
  public IReadOnlyCollection<BuildUnitKey> MarkedNew => markedNew;

  /// <summary>
  /// What this machine remembers about the system's code location, if anything.
  /// </summary>
  public MachineCodeLocation? MachineCodeLocation => machineCodeLocation;

  /// <summary>
  /// Where the system's code is on this machine: the code location the user picked, or whichever
  /// one exists (this machine's own first). A shared code location is resolved against the system
  /// folder. Null when there's none.
  /// </summary>
  public string? CodeLocation
  {
    get
    {
      string? machinePath = machineCodeLocation?.Path;
      string? sharedPath = ResolvedSharedCodeLocation();
      CodeLocationSource? pickedSource = machineCodeLocation?.PickedSource;

      if (pickedSource == CodeLocationSource.Shared && sharedPath is not null)
      {
        return sharedPath;
      }

      return machinePath ?? sharedPath;
    }
  }

  /// <summary>
  /// Turns a path the user typed or picked for a build unit's code into a code path relative to
  /// <see cref="CodeLocation"/>. A full path must be inside the code location; a relative path is
  /// taken as relative to it. The path doesn't have to exist.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no code location, or the path is outside it.
  /// </exception>
  public CodePath CodePathFor(string text)
  {
    string? codeLocation = CodeLocation;
    if (codeLocation is null)
    {
      throw new DomainRuleException(SetCodeLocationFirstReason);
    }

    string trimmed = text.Trim();
    if (!Path.IsPathRooted(trimmed))
    {
      return CodePath.Parse(trimmed);
    }

    string relativePath = Path.GetRelativePath(codeLocation, trimmed);
    return CodePath.Parse(relativePath);
  }

  /// <summary>
  /// Keeps the code location on this machine only, as a full path, and makes it the one used.
  /// It's remembered right away and isn't unsaved work. For a system never saved, it's remembered
  /// at the first save.
  /// </summary>
  public async Task SetMachineCodeLocation(string absolutePath)
  {
    machineCodeLocation = new MachineCodeLocation(absolutePath, CodeLocationSource.Machine);
    await RememberMachineCodeLocation();
  }

  /// <summary>
  /// Shares the code location with everyone who opens the system, as a path relative to the system
  /// folder, and makes it the one used. It's unsaved work until the next save.
  /// </summary>
  /// <exception cref="DomainRuleException">The system has never been saved, so it has no folder yet.</exception>
  public async Task SetSharedCodeLocation(string absolutePath)
  {
    if (FolderPath is null)
    {
      throw new DomainRuleException(SaveBeforeSharingReason);
    }

    string relativePath = Path.GetRelativePath(FolderPath, absolutePath);
    Apply(new SetSharedCodeLocationChange(relativePath));
    await PickCodeLocationSource(CodeLocationSource.Shared);
  }

  /// <summary>
  /// The folder on this machine the system's code artifacts are saved in: the one just picked, the
  /// one it was read with, or, for a system never saved, its default. Null for This system's files.
  /// </summary>
  public string? CodeArtifactsFolder
  {
    get
    {
      if (System.CodeArtifactsStorage == CodeArtifactsStorage.SystemFiles)
      {
        return null;
      }

      SetCodeArtifactsPlaceChange? picked = PendingPlaceChange();
      if (picked is not null)
      {
        return picked.MachineFolder;
      }

      if (Places is not null && !Places.IsShared)
      {
        return Places.ArtifactsFolder;
      }

      return codeArtifactsPlaces.DefaultFolderFor(System.Id);
    }
  }

  /// <summary>
  /// The folder on this machine the system's code artifacts would be saved in if it were This
  /// machine only: <see cref="CodeArtifactsFolder"/> when it is; otherwise the folder it was read
  /// with, if apart, or its default.
  /// </summary>
  public string ProposedCodeArtifactsFolder
  {
    get
    {
      string? folder = CodeArtifactsFolder;
      if (folder is not null)
      {
        return folder;
      }

      if (Places is not null && !Places.IsShared)
      {
        return Places.ArtifactsFolder;
      }

      return codeArtifactsPlaces.DefaultFolderFor(System.Id);
    }
  }

  /// <summary>
  /// Sets where the system's code artifacts are saved. It's unsaved work until the next save, and
  /// always on the system itself, even with a plan open.
  /// </summary>
  /// <param name="storage">Where they're saved.</param>
  /// <param name="machineFolder">The folder on this machine, as a full path, for This machine only.</param>
  /// <exception cref="DomainRuleException">This machine only without a full folder path.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock.</exception>
  public void SetCodeArtifactsPlace(CodeArtifactsStorage storage, string? machineFolder)
  {
    Apply(new SetCodeArtifactsPlaceChange(storage, machineFolder));
  }

  /// <summary>
  /// The move of code artifacts the next save makes, or null when their place isn't changing (or
  /// the system was never saved, so they're in no place yet).
  /// </summary>
  public async Task<CodeArtifactsMove?> PendingCodeArtifactsMove()
  {
    SystemPlaces? newPlaces = PlacesAfterPendingChange();
    if (Places is null || newPlaces is null || PathsAreSame(Places.ArtifactsFolder, newPlaces.ArtifactsFolder))
    {
      return null;
    }

    CodeArtifactsHeld held = await store.CodeArtifactsHeldIn(Places.ArtifactsFolder);
    return new CodeArtifactsMove(Places.ArtifactsFolder, newPlaces.ArtifactsFolder, held.HasData);
  }

  /// <summary>
  /// Deletes the code artifacts this machine keeps for the system, then reads it again: it shows
  /// nothing generated, and is given a fresh default folder. Raises <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="InvalidOperationException">
  /// The system isn't saved, isn't set to This machine only, or has unsaved work.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was deleted.</exception>
  /// <exception cref="IOException">A file can't be deleted.</exception>
  public async Task DeleteMachineCodeArtifacts()
  {
    bool isKeptHere = Places is not null && !Places.IsShared && System.CodeArtifactsStorage == CodeArtifactsStorage.Machine;
    if (!isKeptHere)
    {
      throw new InvalidOperationException(NoMachineCodeArtifactsReason);
    }

    if (HasUnsavedChanges)
    {
      throw new InvalidOperationException(SaveBeforeClearingReason);
    }

    SystemPlaces places = Places!;
    TakeEditLockIn(places.SystemFolder);
    store.DeleteCodeArtifacts(places.ArtifactsFolder);
    string systemFile = store.SystemFileIn(places.SystemFolder);
    await codeArtifactsPlaces.Forget(systemFile);
    StampedSystem reloaded = await LoadSteady(places.SystemFolder, PlanFilesToStamp());
    if (!Editor.IsSession)
    {
      editLock.Release(places.SystemFolder);
    }

    ReadLock();
    UseReloaded(reloaded);
  }

  /// <summary>
  /// Whether a folder already holds code artifacts, and which system they were saved for, so a
  /// person picking it can be warned.
  /// </summary>
  /// <exception cref="SystemFolderException">Its <c>code-artifacts.json</c> can't be read.</exception>
  public Task<CodeArtifactsHeld> CodeArtifactsFolderHolds(string folder) => store.CodeArtifactsHeldIn(folder);

  /// <summary>
  /// Picks which code location to use when the system has both. Remembered on this machine right
  /// away.
  /// </summary>
  public async Task PickCodeLocationSource(CodeLocationSource source)
  {
    string? machinePath = machineCodeLocation?.Path;
    machineCodeLocation = new MachineCodeLocation(machinePath, source);
    await RememberMachineCodeLocation();
  }

  /// <summary>
  /// Notes that a generation run has started, taking the edit lock first, since the run ends in a
  /// change.
  /// </summary>
  /// <exception cref="DomainRuleException">A run is already going.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock.</exception>
  public void BeginGenerating()
  {
    if (IsGenerating)
    {
      throw new DomainRuleException(AlreadyGeneratingReason);
    }

    TakeEditLock();
    IsGenerating = true;
  }

  /// <summary>
  /// Notes that the generation run has ended, however it ended.
  /// </summary>
  public void EndGenerating()
  {
    IsGenerating = false;
  }

  /// <summary>
  /// Marks build units "new" until the system is closed.
  /// </summary>
  public void MarkNew(IEnumerable<BuildUnitKey> buildUnits)
  {
    markedNew.UnionWith(buildUnits);
  }

  /// <summary>
  /// Makes a change to the system and keeps it for the next save. A saved system's edit lock is
  /// taken first; if another app saved since the system was read, it's read again before the
  /// change is made.
  /// </summary>
  /// <exception cref="DomainRuleException">The change would break a rule; nothing was changed.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  public void Apply(ISystemChange change)
  {
    TakeEditLock();
    change.ApplyTo(System);

    pendingChanges.Add(change);
    FollowOpenPlan(change);
    RaiseChanged(change);
  }

  /// <summary>
  /// Opens a plan, closing any other, so the app shows and edits the system as planned. Nothing is
  /// saved. Raises <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no plan at that place.</exception>
  public void OpenPlan(PlanPlace place)
  {
    System.PlanAt(place);
    OpenPlanPlace = place;
    RaiseChanged(null);
  }

  /// <summary>
  /// Opens the plan in a plan file, closing any other. A file in this system's plans folder opens
  /// that plan; a file anywhere else is read, added to the system's plans if it isn't there yet,
  /// and opened. Nothing is saved, and no edit lock is taken. Raises <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="SystemFolderException">The file isn't a plan file, isn't there, or can't be read.</exception>
  /// <exception cref="DomainRuleException">There's no plan with that file in the plans folder.</exception>
  /// <exception cref="IOException">The file can't be read from disk.</exception>
  public async Task OpenPlanFile(string planFilePath)
  {
    string fullPath = Path.GetFullPath(planFilePath);
    PlanPlace place = PlaceOf(fullPath, FolderPath);
    if (!System.HasPlanAt(place))
    {
      Plan plan = await store.LoadPlanFile(fullPath);
      System.AttachPlan(plan);
    }

    OpenPlan(place);
    await NoteRecent(new[] { place });
  }

  /// <summary>
  /// Whether a system file is this system's: it's in this system's folder, which holds only one.
  /// Always false for a system that has never been saved.
  /// </summary>
  /// <param name="systemFilePath">The system file, as a plan file names it.</param>
  public bool IsSystemOf(string systemFilePath)
  {
    if (FolderPath is null)
    {
      return false;
    }

    string fullPath = Path.GetFullPath(systemFilePath);
    string? systemFolder = Path.GetDirectoryName(fullPath);
    if (systemFolder is null)
    {
      return false;
    }

    return PathsAreSame(FolderPath, systemFolder);
  }

  /// <summary>
  /// Closes the open plan, so the app shows the actual state again. Raises <see cref="Changed"/>.
  /// </summary>
  public void ClosePlan()
  {
    OpenPlanPlace = null;
    RaiseChanged(null);
  }

  /// <summary>
  /// Drops every unsaved change, reads the system again from its folder and lets go of the edit
  /// lock. The open plan stays open if it's still there. Does nothing for a system never saved.
  /// Raises <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="SystemFolderException">The folder can't be read.</exception>
  /// <exception cref="IOException">The folder can't be read.</exception>
  public void DiscardUnsavedChanges()
  {
    if (FolderPath is null)
    {
      return;
    }

    string folderPath = FolderPath;
    pendingChanges.Clear();

    // Called on the desktop's UI thread, so the folder is read on a worker thread, as in Apply.
    Task<StampedSystem> reading = Task.Run(() => LoadSteady(folderPath, PlanFilesToStamp()));
    StampedSystem reloaded = reading.GetAwaiter().GetResult();
    if (!Editor.IsSession)
    {
      editLock.Release(folderPath);
    }

    UseReloaded(reloaded);
  }

  /// <summary>
  /// Writes every pending change to the system folder, then empties the pending list. Only the
  /// files the changes touch are written or deleted. The edit lock is held while writing; after,
  /// the desktop and a one-off command let go of it, and a session keeps it.
  /// </summary>
  /// <param name="folderPath">
  /// Where to save. Needed the first time; after that, null saves to the system's folder.
  /// </param>
  /// <param name="carryOver">
  /// When the code artifacts' place changed, what happens to the ones in the old place: moved to the
  /// new place (replacing any there), deleted, or left where they are. The carry-over is done
  /// before anything is written, and the system is then read again from its new place.
  /// </param>
  /// <exception cref="InvalidOperationException">The system has never been saved and no folder was given.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was written.</exception>
  /// <exception cref="IOException">The code artifacts can't be carried over; no pending change was written.</exception>
  public async Task Save(string? folderPath, CodeArtifactsCarryOver carryOver = CodeArtifactsCarryOver.Leave)
  {
    string targetFolder = TargetFolderFor(folderPath);
    SystemPlaces targetPlaces = await TargetPlacesFor(targetFolder);

    TakeEditLockIn(targetFolder);
    string? systemFileBefore = SystemFileListedIn(targetPlaces);
    bool placesChange = !Equals(Places, targetPlaces);
    bool isMovingCodeArtifacts = IsMovingCodeArtifacts(targetPlaces);
    if (isMovingCodeArtifacts)
    {
      CarryOver(Places!.ArtifactsFolder, targetPlaces.ArtifactsFolder, carryOver);
    }

    List<ItemRef> filesToWrite = GatherFilesToWrite();
    bool carriesTheLastRefresh = isMovingCodeArtifacts && carryOver == CodeArtifactsCarryOver.Move && System.LastRefreshedAt is not null;
    if (carriesTheLastRefresh && !filesToWrite.Contains(ItemRef.TheLastRefresh))
    {
      filesToWrite.Add(ItemRef.TheLastRefresh);
    }

    List<ItemRef> filesToDelete = GatherFilesToDelete(filesToWrite);
    await store.Save(System, targetPlaces, filesToWrite, filesToDelete);

    Places = targetPlaces;
    await FollowSystemFileRename(systemFileBefore, targetFolder);
    if (placesChange)
    {
      await RecordArtifactsFolder(targetPlaces, isMovingCodeArtifacts, carryOver);
    }

    await UpdateRecentPlans(filesToWrite, filesToDelete);

    // A watch on a folder that isn't there yet sees nothing, and the save may have just made the
    // code artifacts folder, so its watch starts again.
    StopWatchingArtifactsFolder();
    UpdateWatches();
    pendingChanges.Clear();
    await FlushHeldNotes();
    if (isMovingCodeArtifacts)
    {
      // What's in memory is the old place's code; the new place may hold other code, or none.
      StampedSystem reloaded = await LoadSteady(targetFolder, PlanFilesToStamp());
      UseReloaded(reloaded);
    }
    else
    {
      LoadedStamp = store.StampOf(targetPlaces, PlanFilesToStamp());
      TakePlanPartSeen();
    }

    if (!Editor.IsSession)
    {
      editLock.Release(targetFolder);
    }

    ReadLock();

    await RememberHeldMachineCodeLocation();
    ChangeSummary saved = ChangeSummary.ForOne(ChangeAction.Saved, ItemKind.System, System.Name);
    RaiseChanged(null, saved);
  }

  /// <summary>
  /// Saves every pending change, with the open plan moved to another file first. The plan's old
  /// file isn't deleted: it stays as it was last saved, and the system is read again so it's listed
  /// too. The plan stays open at its new file. If the write fails, the plan stays at its old file.
  /// </summary>
  /// <param name="planFilePath">The plan's new file.</param>
  /// <param name="folderPath">
  /// Where to save the system. Needed the first time; after that, null saves to its folder.
  /// </param>
  /// <exception cref="InvalidOperationException">No plan is open, or the system has never been saved and no folder was given.</exception>
  /// <exception cref="DomainRuleException">The new file is in the plans folder, where a plan has the same ID; nothing was changed.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was written.</exception>
  public async Task SavePlanAs(string planFilePath, string? folderPath)
  {
    PlanPlace place = OpenPlanPlace
      ?? throw new InvalidOperationException("Save As needs an open plan.");
    string targetFolder = TargetFolderFor(folderPath);

    string fullPath = Path.GetFullPath(planFilePath);
    PlanPlace newPlace = PlaceOf(fullPath, targetFolder);
    MovePlanChange move = new MovePlanChange(place, newPlace);
    Apply(move);
    try
    {
      await Save(folderPath);
    }
    catch
    {
      UndoMove(move);
      throw;
    }

    List<string> newPlanFiles = FilesOutsidePlansFolder(new[] { newPlace }).ToList();
    StampedSystem reloaded = await LoadSteady(FolderPath!, newPlanFiles);
    OpenPlanPlace = newPlace;
    UseReloaded(reloaded);
  }

  /// <summary>
  /// Ends an agent's session so this app can edit: takes the edit lock from the session (or from a
  /// holder that's gone stale). Raises <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">Another app that's still working holds it, not a session.</exception>
  public void TakeOverEditLock()
  {
    if (FolderPath is null)
    {
      return;
    }

    editLock.TakeOver(FolderPath);
    ReadLock();
    RaiseChanged(null);
  }

  /// <summary>
  /// Reads the system again if another app saved to its folder since it was read, as long as
  /// there's no unsaved work and no generation run. Raises <see cref="Changed"/> and
  /// <see cref="FolderChanged"/> when it does.
  /// </summary>
  /// <exception cref="SystemFolderException">The folder can't be read now.</exception>
  public async Task ReloadIfFolderChanged()
  {
    if (!CanReload())
    {
      return;
    }

    SystemPlaces places = Places!;
    FolderStamp stamp = store.StampOf(places, PlanFilesToStamp());
    if (stamp.Equals(LoadedStamp))
    {
      return;
    }

    StampedSystem reloaded = await LoadSteady(places.SystemFolder, PlanFilesToStamp());
    if (!CanReload())
    {
      return;
    }

    UseReloaded(reloaded);
  }

  /// <summary>
  /// Closes the system: stops watching its folder and lets go of the edit lock, unless it's held
  /// by a session, which keeps it until the session ends. Any unsaved work is dropped.
  /// </summary>
  public void Close()
  {
    isClosed = true;
    UpdateWatches();
    settingsWatch?.Dispose();
    heartbeat.Dispose();

    if (FolderPath is not null && !Editor.IsSession)
    {
      editLock.Release(FolderPath);
    }
  }

  // A system never saved has no folder, so no lock: its first save takes one.
  private void TakeEditLock()
  {
    if (FolderPath is null)
    {
      return;
    }

    TakeEditLockIn(FolderPath);
    if (!HasUnsavedChanges)
    {
      ReloadIfFolderChanged(Places!);
    }
  }

  // A refused take shows who holds the lock, so screens can go read-only.
  private void TakeEditLockIn(string folderPath)
  {
    try
    {
      editLock.Take(folderPath);
    }
    catch (DomainRuleException)
    {
      ReadLock();
      RaiseChanged(null);
      throw;
    }

    ReadLock();
  }

  // The system folder is watched once it has one, and so are its code artifacts folder when that's
  // apart and the open plan's file when it's outside the plans folder: another app writing any of
  // them reloads the system. Opening another plan moves the file watch, a reload that moves the
  // code artifacts moves that watch, and closing the system stops them all.
  private void UpdateWatches()
  {
    bool isWatchable = FolderPath is not null && !isClosed;
    if (!isWatchable)
    {
      folderWatch?.Dispose();
      folderWatch = null;
    }
    else if (folderWatch is null)
    {
      folderWatch = folderWatcher.Watch(FolderPath!, () => InBackground(OnFolderTouched));
    }

    UpdateArtifactsWatch(isWatchable);

    string? planFile = isWatchable ? PlanFilesToStamp().SingleOrDefault() : null;
    if (planFile == watchedPlanFile)
    {
      return;
    }

    planFileWatch?.Dispose();
    planFileWatch = null;
    watchedPlanFile = planFile;
    if (planFile is not null)
    {
      planFileWatch = folderWatcher.WatchFile(planFile, () => InBackground(OnFolderTouched));
    }
  }

  private void UpdateArtifactsWatch(bool isWatchable)
  {
    bool isApart = isWatchable && Places is not null && !Places.IsShared;
    string? artifactsFolder = isApart ? Places!.ArtifactsFolder : null;
    if (artifactsFolder == watchedArtifactsFolder)
    {
      return;
    }

    StopWatchingArtifactsFolder();
    watchedArtifactsFolder = artifactsFolder;
    if (artifactsFolder is not null)
    {
      artifactsWatch = folderWatcher.Watch(artifactsFolder, () => InBackground(OnFolderTouched));
    }
  }

  private void StopWatchingArtifactsFolder()
  {
    artifactsWatch?.Dispose();
    artifactsWatch = null;
    watchedArtifactsFolder = null;
  }

  // The plan files outside the folder that the stamp covers: the open plan's, if it's outside.
  private List<string> PlanFilesToStamp()
  {
    IEnumerable<PlanPlace> openPlace = OpenPlanPlace is null ? Array.Empty<PlanPlace>() : new[] { OpenPlanPlace };
    return FilesOutsidePlansFolder(openPlace).ToList();
  }

  // Watches and heartbeats call back on a worker thread. Their work is a write like any other: it
  // runs in the background, behind the write gate, never on the thread that opened the system (the
  // desktop's UI thread). Screens hear of what it changed on that thread, through OpenSystemApi.
  // With no owner thread (tests, the command line), it starts on the calling thread.
  private void InBackground(Func<Task> work)
  {
    if (ownerContext is null)
    {
      _ = Writes.RunAsync(work);
      return;
    }

    _ = Task.Run(() => Writes.RunAsync(work));
  }

  private void InBackground(Action work)
  {
    InBackground(() =>
    {
      work();
      return Task.CompletedTask;
    });
  }

  private async Task OnFolderTouched()
  {
    if (isClosed)
    {
      return;
    }

    EditLockRecord? before = LockRecord;
    ReadLock();
    if (before?.HolderId != LockRecord?.HolderId)
    {
      RaiseChanged(null);
    }

    await FollowFolderTouch();
  }

  // Notes another app wrote are read first. When they're all that changed, the folder is taken as
  // read again, so nothing reloads and unsaved work stays; otherwise the usual reload runs.
  private async Task FollowFolderTouch()
  {
    await Notes.Reread();
    if (await TakeStampIfOnlyThreadsChanged())
    {
      return;
    }

    await ReloadWhenReadable();
  }

  // Only the open plan's file changed since the folder was read, and only in its threads: its plan
  // part is the one seen when it was read or saved.
  private async Task<bool> TakeStampIfOnlyThreadsChanged()
  {
    string? planFile = Notes.PlanFile;
    if (isClosed || FolderPath is null || LoadedStamp is null || planFile is null || planPartSeen is not (string seenFile, string seenPart) || seenFile != planFile)
    {
      return false;
    }

    FolderStamp stamp = store.StampOf(Places!, PlanFilesToStamp());
    string stampPath = FolderStamp.PathOf(FolderPath, planFile);
    if (!stamp.DiffersOnlyIn(LoadedStamp, stampPath))
    {
      return false;
    }

    string? planPart = await Notes.PlanPartOfOpenFile();
    if (planPart != seenPart)
    {
      return false;
    }

    LoadedStamp = stamp;
    return true;
  }

  private async Task OnSettingsTouched()
  {
    if (isClosed)
    {
      return;
    }

    await RereadMachineCodeLocation();
    await ReloadIfRecentPlansChanged();
  }

  // Another app on this machine may have opened or saved a plan file for this system, which puts
  // it on the recent plans this system lists.
  private async Task ReloadIfRecentPlansChanged()
  {
    if (!CanReload())
    {
      return;
    }

    SystemPlaces places = Places!;
    try
    {
      string systemFilePath = store.SystemFileIn(places.SystemFolder);
      IReadOnlyList<string> recent = await recentPlans.For(systemFilePath);
      if (ListsRecentPlans(recent))
      {
        return;
      }

      StampedSystem reloaded = await Task.Run(() => LoadSteady(places.SystemFolder, PlanFilesToStamp()));
      if (!CanReload())
      {
        return;
      }

      UseReloaded(reloaded);
    }
    catch (Exception exception) when (exception is SystemFolderException or IOException or UnauthorizedAccessException)
    {
      return;
    }
  }

  private bool ListsRecentPlans(IReadOnlyList<string> recent)
  {
    IEnumerable<PlanPlace> places = System.Plans.Select(plan => plan.Place);
    HashSet<string> listed = FilesOutsidePlansFolder(places).ToHashSet(StringComparer.Ordinal);
    return listed.SetEquals(recent);
  }

  private static IEnumerable<string> FilesOutsidePlansFolder(IEnumerable<PlanPlace> places)
  {
    return places
      .Where(place => !place.IsInPlansFolder)
      .Select(place => place.FilePath!);
  }

  // Another app on this machine may have set the code location or the pick between the two.
  private async Task RereadMachineCodeLocation()
  {
    if (FolderPath is null)
    {
      return;
    }

    MachineCodeLocation? read;
    try
    {
      read = await codeLocationSettings.Get(FolderPath);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      return;
    }

    bool isSamePath = read?.Path == machineCodeLocation?.Path;
    bool isSamePick = read?.PickedSource == machineCodeLocation?.PickedSource;
    if (isSamePath && isSamePick)
    {
      return;
    }

    machineCodeLocation = read;
    RaiseChanged(null);
  }

  // Keeps the lock fresh while it protects unsaved work or a generation run.
  private void Beat()
  {
    bool isHeld = LockRecord?.HolderId == Editor.Id;
    bool hasWorkToProtect = HasUnsavedChanges || IsGenerating;
    if (isClosed || FolderPath is null || !isHeld || !hasWorkToProtect)
    {
      return;
    }

    editLock.Refresh(FolderPath);
  }

  private void ReadLock()
  {
    if (FolderPath is null)
    {
      LockRecord = null;
      return;
    }

    LockRecord = editLock.Read(FolderPath);
  }

  private void ReloadIfFolderChanged(SystemPlaces places)
  {
    if (LoadedStamp is null)
    {
      return;
    }

    FolderStamp stamp = store.StampOf(places, PlanFilesToStamp());
    if (stamp.Equals(LoadedStamp))
    {
      return;
    }

    // Apply is synchronous, so the folder is read on a worker thread: a read continuing on a
    // blocked calling thread with its own context would never finish.
    Task<StampedSystem> reading = Task.Run(() => LoadSteady(places.SystemFolder, PlanFilesToStamp()));
    StampedSystem reloaded = reading.GetAwaiter().GetResult();
    UseReloaded(reloaded);
  }

  private Task<StampedSystem> LoadSteady(string systemFolder, IReadOnlyCollection<string> planFiles)
  {
    return SystemSessions.LoadSteady(store, recentPlans, codeArtifactsPlaces, systemFolder, planFiles);
  }

  // Only a system read from a folder, with nothing of its own that a reload would lose.
  private bool CanReload()
  {
    bool hasOwnWork = HasUnsavedChanges || IsGenerating;
    return !isClosed && !hasOwnWork && FolderPath is not null && LoadedStamp is not null;
  }

  private void UseReloaded(StampedSystem reloaded)
  {
    System = reloaded.System;
    LoadedStamp = reloaded.Stamp;
    Places = reloaded.Places;
    RaiseChanged(null);
    TakePlanPartSeen();
    FolderChanged?.Invoke(this, EventArgs.Empty);
  }

  // A folder caught half way through another app's save can't be read; its next write calls back
  // again, and the reload is tried then.
  private async Task ReloadWhenReadable()
  {
    try
    {
      await ReloadIfFolderChanged();
    }
    catch (Exception exception) when (exception is SystemFolderException or IOException or UnauthorizedAccessException)
    {
      return;
    }
  }

  // After a save, plan files written outside a plans folder go on this machine's recent plans for
  // the system, and those deleted come off it.
  private async Task UpdateRecentPlans(IEnumerable<ItemRef> filesWritten, IEnumerable<ItemRef> filesDeleted)
  {
    List<string> written = FilesOutsidePlansFolder(PlanPlacesOf(filesWritten)).ToList();
    List<string> deleted = FilesOutsidePlansFolder(PlanPlacesOf(filesDeleted)).ToList();
    if (FolderPath is null || written.Count + deleted.Count == 0)
    {
      return;
    }

    string systemFilePath = store.SystemFileIn(FolderPath);
    foreach (string planFile in written)
    {
      await recentPlans.Note(systemFilePath, planFile);
    }

    foreach (string planFile in deleted)
    {
      await recentPlans.Forget(systemFilePath, planFile);
    }
  }

  private static IEnumerable<PlanPlace> PlanPlacesOf(IEnumerable<ItemRef> files)
  {
    return files.Where(item => item.IsPlan).Select(item => item.PlanPlace!);
  }

  // Plan files outside the plans folder go on this machine's recent plans for the system, once
  // it has a folder.
  private async Task NoteRecent(IEnumerable<PlanPlace> places)
  {
    if (FolderPath is null)
    {
      return;
    }

    List<string> planFiles = FilesOutsidePlansFolder(places).ToList();

    if (planFiles.Count == 0)
    {
      return;
    }

    string systemFilePath = store.SystemFileIn(FolderPath);
    foreach (string planFile in planFiles)
    {
      await recentPlans.Note(systemFilePath, planFile);
    }
  }

  // A file in this system's plans folder is named by its file name there; any other by its path.
  private static PlanPlace PlaceOf(string fullPath, string? systemFolder)
  {
    string fileName = Path.GetFileName(fullPath);
    PlanPlace inPlansFolder = PlanPlace.InPlansFolder(fileName);
    string? plansFolderPath = inPlansFolder.FullPathIn(systemFolder);
    if (plansFolderPath is not null && PathsAreSame(plansFolderPath, fullPath))
    {
      return inPlansFolder;
    }

    return PlanPlace.AtFile(fullPath);
  }

  private static bool PathsAreSame(string first, string second)
  {
    string firstFull = Path.GetFullPath(first);
    string secondFull = Path.GetFullPath(second);
    return string.Equals(firstFull, secondFull, StringComparison.Ordinal);
  }

  // The open plan follows its file when an edit renames it.
  private void FollowOpenPlan(ISystemChange change)
  {
    if (change is EditPlanChange edit && edit.Place == OpenPlanPlace)
    {
      OpenPlanPlace = edit.NewPlace;
    }

    if (change is MovePlanChange move && move.Place == OpenPlanPlace)
    {
      OpenPlanPlace = move.NewPlace;
    }
  }

  private string TargetFolderFor(string? folderPath)
  {
    return folderPath ?? FolderPath
      ?? throw new InvalidOperationException("A system's first save needs a folder.");
  }

  private SetCodeArtifactsPlaceChange? PendingPlaceChange()
  {
    return pendingChanges.OfType<SetCodeArtifactsPlaceChange>().LastOrDefault();
  }

  // The places a saved system's code artifacts go to once its pending place change is saved; null
  // with no such change, since only that change moves them.
  private SystemPlaces? PlacesAfterPendingChange()
  {
    SetCodeArtifactsPlaceChange? picked = PendingPlaceChange();
    if (Places is null || picked is null)
    {
      return null;
    }

    if (picked.MachineFolder is null)
    {
      return SystemPlaces.Shared(Places.SystemFolder);
    }

    return SystemPlaces.Apart(Places.SystemFolder, picked.MachineFolder);
  }

  // A save to the folder the system is in keeps its places. A first save, or a save to another
  // folder, works them out from the system's choice, giving a This machine only system its default
  // code artifacts folder there.
  private async Task<SystemPlaces> TargetPlacesFor(string targetFolder)
  {
    if (Places is not null && Places.SystemFolder == targetFolder)
    {
      return PlacesAfterPendingChange() ?? Places;
    }

    string? pickedFolder = PendingPlaceChange()?.MachineFolder;
    if (pickedFolder is not null)
    {
      return SystemPlaces.Apart(targetFolder, pickedFolder);
    }

    string systemFileName = System.Id.Value + SystemFileFormat.Extension;
    string systemFile = Path.Combine(targetFolder, systemFileName);
    return await codeArtifactsPlaces.PlacesFor(targetFolder, systemFile, System.CodeArtifactsStorage, System.Id);
  }

  // This machine's list keys a code artifacts folder by its system file, so a save that renames the
  // system file is followed. Only a folder already saved, with its code artifacts apart before or
  // after, can have an entry to follow.
  private string? SystemFileListedIn(SystemPlaces targetPlaces)
  {
    bool isSavedHere = Places is not null && Places.SystemFolder == targetPlaces.SystemFolder;
    bool isApart = Places is not null && (!Places.IsShared || !targetPlaces.IsShared);
    if (!isSavedHere || !isApart)
    {
      return null;
    }

    return store.SystemFileIn(targetPlaces.SystemFolder);
  }

  // Code artifacts move only when a saved system's place changes in the same system folder; a first
  // save, or a save to another folder, has nothing here yet to carry over.
  private bool IsMovingCodeArtifacts(SystemPlaces targetPlaces)
  {
    bool isSavedHere = Places is not null && Places.SystemFolder == targetPlaces.SystemFolder;
    return isSavedHere && !PathsAreSame(Places!.ArtifactsFolder, targetPlaces.ArtifactsFolder);
  }

  // Moving replaces whatever the new place already holds.
  private void CarryOver(string fromFolder, string toFolder, CodeArtifactsCarryOver carryOver)
  {
    if (carryOver == CodeArtifactsCarryOver.Move)
    {
      store.DeleteCodeArtifacts(toFolder);
      store.MoveCodeArtifacts(fromFolder, toFolder);
    }
    else if (carryOver == CodeArtifactsCarryOver.Delete)
    {
      store.DeleteCodeArtifacts(fromFolder);
    }
  }

  // A folder apart is remembered on this machine. One left behind with its code artifacts stays
  // listed, so it can be cleared later; one emptied by the carry-over is dropped.
  private async Task RecordArtifactsFolder(SystemPlaces targetPlaces, bool isMovingCodeArtifacts, CodeArtifactsCarryOver carryOver)
  {
    string systemFile = store.SystemFileIn(targetPlaces.SystemFolder);
    if (!targetPlaces.IsShared)
    {
      await codeArtifactsPlaces.Remember(systemFile, targetPlaces.ArtifactsFolder);
      return;
    }

    bool isEmptied = isMovingCodeArtifacts && carryOver != CodeArtifactsCarryOver.Leave;
    if (isEmptied)
    {
      await codeArtifactsPlaces.Forget(systemFile);
    }
  }

  private async Task FollowSystemFileRename(string? systemFileBefore, string targetFolder)
  {
    if (systemFileBefore is null)
    {
      return;
    }

    string systemFileAfter = store.SystemFileIn(targetFolder);
    if (PathsAreSame(systemFileBefore, systemFileAfter))
    {
      return;
    }

    await codeArtifactsPlaces.FollowRename(systemFileBefore, systemFileAfter);
  }

  private static SystemPlaces? PlacesOf(string? folderPath, string? artifactsFolder)
  {
    if (folderPath is null)
    {
      return null;
    }

    if (artifactsFolder is null)
    {
      return SystemPlaces.Shared(folderPath);
    }

    return SystemPlaces.Apart(folderPath, artifactsFolder);
  }

  // A Save As whose write failed: the plan goes back to its old file, still open.
  private void UndoMove(MovePlanChange move)
  {
    pendingChanges.Remove(move);
    System.MovePlan(move.NewPlace, move.Place);
    OpenPlanPlace = move.Place;
    RaiseChanged(null);
  }

  // A plan deleted here, or gone after a reload, is closed before anyone hears of the change, and
  // the planned view is rebuilt from what's there now.
  private void RaiseChanged(ISystemChange? change, ChangeSummary? summary = null)
  {
    bool openPlanIsGone = OpenPlanPlace is not null && !System.HasPlanAt(OpenPlanPlace);
    if (openPlanIsGone)
    {
      OpenPlanPlace = null;
    }

    PlannedView = OpenPlanPlace is null ? null : OverlayMerge.Build(System, System.PlanAt(OpenPlanPlace), signature);
    UpdateWatches();
    FollowOpenPlanFile();

    SystemChangedEventArgs args = new SystemChangedEventArgs(change, summary);
    Changed?.Invoke(this, args);
  }

  // Notes follow the open plan's file: read from it once it's saved, held until then.
  private void FollowOpenPlanFile()
  {
    if (OpenPlanPlace is null)
    {
      Notes.UsePlanFile(null, false);
      return;
    }

    string? planFile = OpenPlanPlace.FullPathIn(FolderPath);
    bool isSaved = planFile is not null && !IsMadeByPendingChange(OpenPlanPlace);
    string? followed = Notes.PlanFile;
    string? movedFromFile = MovedFrom(OpenPlanPlace)?.FullPathIn(FolderPath);
    if (!isSaved && planFile is not null && movedFromFile is not null && movedFromFile == followed)
    {
      Notes.CarryOver(planFile);
      return;
    }

    Notes.UsePlanFile(planFile, isSaved);
    if (Notes.PlanFile != followed)
    {
      TakePlanPartSeen();
    }
  }

  // Where a plan at this place was moved or renamed from since the last save, or null.
  private PlanPlace? MovedFrom(PlanPlace place)
  {
    for (int index = pendingChanges.Count - 1; index >= 0; index--)
    {
      PlanPlace? from = pendingChanges[index] switch
      {
        EditPlanChange edit when edit.NewPlace == place && edit.Place != place => edit.Place,
        MovePlanChange move when move.NewPlace == place => move.Place,
        _ => null,
      };

      if (from is not null)
      {
        return from;
      }
    }

    return null;
  }

  // Threads held for a plan file never written before go to it once a save has written it.
  private async Task FlushHeldNotes()
  {
    if (OpenPlanPlace is null || OpenPlanPlace.FullPathIn(FolderPath) != Notes.PlanFile)
    {
      return;
    }

    await Notes.Flush();
  }

  // Remembers the open plan file's plan part as read now, so a later touch can tell whether only
  // its threads changed. Read on a worker thread, as the desktop calls this on its UI thread.
  private void TakePlanPartSeen()
  {
    string? planFile = Notes.PlanFile;
    if (planFile is null)
    {
      planPartSeen = null;
      return;
    }

    string? planPart = Task.Run(Notes.PlanPartOfOpenFile).GetAwaiter().GetResult();
    planPartSeen = (planFile, planPart);
  }

  // A plan at this place has no file until the next save: it was started, renamed or moved there.
  private bool IsMadeByPendingChange(PlanPlace place)
  {
    foreach (ISystemChange change in pendingChanges)
    {
      bool isMadeHere = change switch
      {
        StartPlanChange start => start.Place == place,
        EditPlanChange edit => edit.NewPlace == place && edit.Place != place,
        MovePlanChange move => move.NewPlace == place,
        _ => false,
      };

      if (isMadeHere)
      {
        return true;
      }
    }

    return false;
  }

  // A note write touches the plan file; when the folder was as last read just before, it's taken
  // as read again just after, so the write doesn't look like another app's save.
  private async Task KeepStampAcross(Func<Task> write)
  {
    bool wasCurrent = Places is not null && LoadedStamp is not null && store.StampOf(Places, PlanFilesToStamp()).Equals(LoadedStamp);
    await write();
    if (wasCurrent)
    {
      LoadedStamp = store.StampOf(Places!, PlanFilesToStamp());
    }
  }

  private string? ResolvedSharedCodeLocation()
  {
    string? relativePath = System.SharedCodeLocation;
    if (relativePath is null || FolderPath is null)
    {
      return null;
    }

    string combinedPath = Path.Combine(FolderPath, relativePath);
    return Path.GetFullPath(combinedPath);
  }

  private async Task RememberMachineCodeLocation()
  {
    if (FolderPath is null)
    {
      isMachineCodeLocationHeld = true;
    }
    else
    {
      await WriteMachineCodeLocation(FolderPath);
    }

    RaiseChanged(null);
  }

  private async Task RememberHeldMachineCodeLocation()
  {
    if (!isMachineCodeLocationHeld)
    {
      return;
    }

    await WriteMachineCodeLocation(FolderPath!);
    isMachineCodeLocationHeld = false;
  }

  private async Task WriteMachineCodeLocation(string folderPath)
  {
    string? machinePath = machineCodeLocation?.Path;
    if (machinePath is not null)
    {
      await codeLocationSettings.SetPath(folderPath, machinePath);
    }

    CodeLocationSource? pickedSource = machineCodeLocation?.PickedSource;
    if (pickedSource is not null)
    {
      await codeLocationSettings.SetPickedSource(folderPath, pickedSource.Value);
    }
  }

  private List<ItemRef> GatherFilesToWrite()
  {
    return pendingChanges
      .SelectMany(change => change.FilesToWrite)
      .Distinct()
      .Where(ExistsNow)
      .ToList();
  }

  private List<ItemRef> GatherFilesToDelete(List<ItemRef> filesToWrite)
  {
    // A plan moved by Save As keeps its old file, as it was last saved.
    List<ItemRef> movedAway = pendingChanges
      .OfType<MovePlanChange>()
      .Select(move => ItemRef.ForPlan(move.Place))
      .ToList();
    IEnumerable<ItemRef> writtenButGone = pendingChanges
      .SelectMany(change => change.FilesToWrite)
      .Where(item => !ExistsNow(item) && !movedAway.Contains(item));

    return pendingChanges
      .SelectMany(change => change.FilesToDelete)
      .Concat(writtenButGone)
      .Distinct()
      .Where(item => !filesToWrite.Contains(item))
      .ToList();
  }

  private bool ExistsNow(ItemRef item)
  {
    if (item.IsSystem || item.IsLastRefresh)
    {
      return true;
    }

    if (item.IsExternalSystem)
    {
      return System.ExternalSystems.Any(externalSystem => externalSystem.Id == item.ExternalSystemId);
    }

    if (item.IsRegion)
    {
      return System.Regions.Any(region => region.Id == item.RegionId);
    }

    if (item.IsExternalPackage)
    {
      return System.ExternalPackages.Any(package => package.Key == item.PackageKey);
    }

    if (item.IsPlan)
    {
      return System.HasPlanAt(item.PlanPlace!);
    }

    Component? component = System.Components.FirstOrDefault(candidate => candidate.Id == item.ComponentId);
    if (component is null)
    {
      return false;
    }

    if (item.BuildUnitId is null)
    {
      return true;
    }

    BuildUnit? buildUnit = component.BuildUnits.FirstOrDefault(candidate => candidate.Id == item.BuildUnitId);
    if (item.IsBuildUnitCode)
    {
      return buildUnit?.Code is not null;
    }

    return buildUnit is not null;
  }
}

