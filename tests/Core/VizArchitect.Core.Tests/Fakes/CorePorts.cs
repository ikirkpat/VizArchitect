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
  /// The folder default code artifacts folders are made in when a test doesn't give its own places.
  /// </summary>
  public static readonly string ArtifactsRoot = Path.GetFullPath("/artifacts");

  /// <summary>
  /// Ports over these fakes; any left out are new, empty fakes, and the clock shows 10:00. Code
  /// artifacts places are worked out over an empty list and disk, in <see cref="ArtifactsRoot"/>.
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
    PlanningHelpFinder? planningHelp = null,
    CodeArtifactsPlaces? codeArtifactsPlaces = null)
  {
    IEditLockStore lockStore = editLockStore ?? new FakeEditLockStore();
    IClock usedClock = clock ?? FakeClock.AtTen();
    IFolderWatcher watcher = folderWatcher ?? new FakeFolderWatcher();
    IHeartbeat usedHeartbeat = heartbeat ?? new FakeHeartbeat();
    IRecentPlans usedRecentPlans = recentPlans ?? new FakeRecentPlans();
    IPlanNoteStore usedNoteStore = noteStore ?? new FakePlanNoteStore();
    INoteAuthorFinder usedNoteAuthorFinder = noteAuthorFinder ?? FakeNoteAuthorFinder.Person();
    CodeArtifactsPlaces usedPlaces = codeArtifactsPlaces ?? new CodeArtifactsPlaces(new FakeCodeArtifactsFolders(), new FakeDiskProbe(), ArtifactsRoot);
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
      usedPlaces,
      PlanningHelp: planningHelp);
  }
}
