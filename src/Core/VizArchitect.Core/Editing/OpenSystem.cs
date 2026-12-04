using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing;

/// <summary>
/// The system open in the app. Holds the system with every change already applied, plus the list
/// of changes made since the last save. Every change to the system goes through here.
/// </summary>
public sealed class OpenSystem
{
  /// <summary>Why a never-saved system's code location can't be shared yet.</summary>
  public const string SaveBeforeSharingReason =
    "Save the system first, so its code location can be shared relative to its folder.";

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
  private readonly ICodeLocationSettings codeLocationSettings;
  private readonly EditLock editLock;
  private readonly IFolderWatcher folderWatcher;
  private readonly SynchronizationContext? ownerContext;
  private readonly IDisposable heartbeat;
  private IDisposable? folderWatch;
  private readonly IDisposable? settingsWatch;
  private bool isClosed;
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
  public OpenSystem(
    SoftwareSystem system,
    string? folderPath,
    OpenSystemPorts ports,
    Editor editor,
    MachineCodeLocation? machineCodeLocation = null,
    FolderStamp? loadedStamp = null)
  {
    System = system;
    FolderPath = folderPath;
    store = ports.Store;
    codeLocationSettings = ports.CodeLocationSettings;
    Clock = ports.Clock;
    editLock = new EditLock(ports.EditLockStore, ports.Clock, editor);
    folderWatcher = ports.FolderWatcher;
    this.machineCodeLocation = machineCodeLocation;
    LoadedStamp = loadedStamp;
    ownerContext = SynchronizationContext.Current;
    ReadLock();
    WatchFolder();

    TimeSpan interval = TimeSpan.FromSeconds(HeartbeatSeconds);
    heartbeat = ports.Heartbeat.Start(interval, () => OnOwnerThread(Beat));

    if (ports.SettingsFolderPath is not null)
    {
      settingsWatch = folderWatcher.Watch(ports.SettingsFolderPath, () => OnOwnerThread(OnSettingsTouched));
    }
  }

  /// <summary>
  /// Raised after anything about the open system changes, so screens can reload. Its details name
  /// the change just applied, if any.
  /// </summary>
  public event EventHandler<SystemChangedEventArgs>? Changed;

  /// <summary>
  /// Raised after the system was read again because another app saved to its folder, just after
  /// <see cref="Changed"/>. Raised on the thread that opened the system.
  /// </summary>
  public event EventHandler? FolderChanged;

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
  public string? FolderPath { get; private set; }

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
  /// The plan open now, or null when the actual state is shown. Session state; never saved.
  /// </summary>
  public ItemId? OpenPlanId { get; private set; }

  /// <summary>
  /// The system as the open plan has it, rebuilt whenever the system changes or is read again;
  /// null with no plan open. Never saved.
  /// </summary>
  public PlannedSystem? PlannedView { get; private set; }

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
  /// <exception cref="DomainRuleException">There's no plan with that ID.</exception>
  public void OpenPlan(ItemId id)
  {
    System.PlanWithId(id);
    OpenPlanId = id;
    RaiseChanged(null);
  }

  /// <summary>
  /// Closes the open plan, so the app shows the actual state again. Raises <see cref="Changed"/>.
  /// </summary>
  public void ClosePlan()
  {
    OpenPlanId = null;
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
    Task<StampedSystem> reading = Task.Run(() => SystemSessions.LoadSteady(store, folderPath));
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
  /// <exception cref="InvalidOperationException">The system has never been saved and no folder was given.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was written.</exception>
  public async Task Save(string? folderPath)
  {
    string targetFolder = folderPath ?? FolderPath
      ?? throw new InvalidOperationException("A system's first save needs a folder.");

    TakeEditLockIn(targetFolder);
    List<ItemRef> filesToWrite = GatherFilesToWrite();
    List<ItemRef> filesToDelete = GatherFilesToDelete(filesToWrite);
    await store.Save(System, targetFolder, filesToWrite, filesToDelete);

    FolderPath = targetFolder;
    WatchFolder();
    pendingChanges.Clear();
    LoadedStamp = store.StampOf(targetFolder);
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

    string folderPath = FolderPath!;
    FolderStamp stamp = store.StampOf(folderPath);
    if (stamp.Equals(LoadedStamp))
    {
      return;
    }

    StampedSystem reloaded = await SystemSessions.LoadSteady(store, folderPath);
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
    folderWatch?.Dispose();
    folderWatch = null;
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
      ReloadIfFolderChanged(FolderPath);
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

  private void WatchFolder()
  {
    if (FolderPath is null || folderWatch is not null)
    {
      return;
    }

    folderWatch = folderWatcher.Watch(FolderPath, () => OnOwnerThread(OnFolderTouched));
  }

  // Watches and heartbeats call back on a worker thread; their work runs on the thread that opened
  // the system (the desktop's UI thread), so screens only ever hear from Core on it.
  private void OnOwnerThread(Action action)
  {
    if (ownerContext is null)
    {
      action();
      return;
    }

    ownerContext.Post(_ => action(), null);
  }

  private void OnFolderTouched()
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

    _ = ReloadWhenReadable();
  }

  private void OnSettingsTouched()
  {
    if (isClosed)
    {
      return;
    }

    _ = RereadMachineCodeLocation();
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

  private void ReloadIfFolderChanged(string folderPath)
  {
    if (LoadedStamp is null)
    {
      return;
    }

    FolderStamp stamp = store.StampOf(folderPath);
    if (stamp.Equals(LoadedStamp))
    {
      return;
    }

    // Apply is synchronous and the desktop calls it on its UI thread, so the folder is read on a
    // worker thread: a read continuing on the blocked UI thread would never finish.
    Task<StampedSystem> reading = Task.Run(() => SystemSessions.LoadSteady(store, folderPath));
    StampedSystem reloaded = reading.GetAwaiter().GetResult();
    UseReloaded(reloaded);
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
    RaiseChanged(null);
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

  // The open plan follows a new ID.
  private void FollowOpenPlan(ISystemChange change)
  {
    if (change is EditPlanChange edit && edit.CurrentId == OpenPlanId)
    {
      OpenPlanId = edit.Id;
    }
  }

  // A plan deleted here, or gone after a reload, is closed before anyone hears of the change, and
  // the planned view is rebuilt from what's there now.
  private void RaiseChanged(ISystemChange? change, ChangeSummary? summary = null)
  {
    bool openPlanIsGone = OpenPlanId is not null && System.Plans.All(plan => plan.Id != OpenPlanId);
    if (openPlanIsGone)
    {
      OpenPlanId = null;
    }

    PlannedView = OpenPlanId is null ? null : OverlayMerge.Build(System, System.PlanWithId(OpenPlanId));

    SystemChangedEventArgs args = new SystemChangedEventArgs(change, summary);
    Changed?.Invoke(this, args);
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
    IEnumerable<ItemRef> writtenButGone = pendingChanges
      .SelectMany(change => change.FilesToWrite)
      .Where(item => !ExistsNow(item));

    return pendingChanges
      .SelectMany(change => change.FilesToDelete)
      .Concat(writtenButGone)
      .Distinct()
      .Where(item => !filesToWrite.Contains(item))
      .ToList();
  }

  private bool ExistsNow(ItemRef item)
  {
    if (item.IsSystem)
    {
      return true;
    }

    if (item.IsExternalSystem)
    {
      return System.ExternalSystems.Any(externalSystem => externalSystem.Id == item.ExternalSystemId);
    }

    if (item.IsExternalPackage)
    {
      return System.ExternalPackages.Any(package => package.Key == item.PackageKey);
    }

    if (item.IsPlan)
    {
      return System.Plans.Any(plan => plan.Id == item.PlanId);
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

