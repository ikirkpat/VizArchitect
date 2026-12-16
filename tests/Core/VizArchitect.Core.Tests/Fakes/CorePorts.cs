using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Builds the ports an open system uses out of fakes, so a test passes only the ones it looks at.
/// </summary>
public static class CorePorts
{
  /// <summary>
  /// Ports over these fakes; any left out are new, empty fakes, and the clock shows 10:00.
  /// </summary>
  public static OpenSystemPorts With(
    ISystemFolderStore store,
    ICodeLocationSettings settings,
    IEditLockStore? editLockStore = null,
    IClock? clock = null,
    IFolderWatcher? folderWatcher = null,
    IHeartbeat? heartbeat = null,
    IRecentPlans? recentPlans = null,
    IPlanNoteStore? noteStore = null,
    INoteAuthorFinder? noteAuthorFinder = null,
    PlanningHelpFinder? planningHelp = null)
  {
    IEditLockStore lockStore = editLockStore ?? new FakeEditLockStore();
    IClock usedClock = clock ?? FakeClock.AtTen();
    IFolderWatcher watcher = folderWatcher ?? new FakeFolderWatcher();
    IHeartbeat usedHeartbeat = heartbeat ?? new FakeHeartbeat();
    IRecentPlans usedRecentPlans = recentPlans ?? new FakeRecentPlans();
    IPlanNoteStore usedNoteStore = noteStore ?? new FakePlanNoteStore();
    INoteAuthorFinder usedNoteAuthorFinder = noteAuthorFinder ?? FakeNoteAuthorFinder.Person();
    return new OpenSystemPorts(
      store,
      settings,
      lockStore,
      usedClock,
      watcher,
      usedHeartbeat,
      usedRecentPlans,
      usedNoteStore,
      usedNoteAuthorFinder,
      PlanningHelp: planningHelp);
  }
}
