using VizArchitect.Core.Api;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Editing;

/// <summary>
/// Everything outside the system that an open system reads, writes or waits on.
/// </summary>
/// <param name="Store">Reads and writes the system folder.</param>
/// <param name="CodeLocationSettings">This machine's code location settings.</param>
/// <param name="EditLockStore">Reads and writes the folder's edit lock record.</param>
/// <param name="Clock">Tells the time, for the edit lock.</param>
/// <param name="FolderWatcher">Says when other apps write to the system folder.</param>
/// <param name="Heartbeat">Keeps a held edit lock fresh.</param>
/// <param name="RecentPlans">This machine's recent plans, outside every plans folder.</param>
/// <param name="NoteStore">Reads and writes the threads in plan files.</param>
/// <param name="NoteAuthorFinder">Finds who writes this app's notes; each app supplies its own.</param>
/// <param name="CodeArtifactsPlaces">Works out where each system's code artifacts are on this machine.</param>
/// <param name="SettingsFolderPath">
/// The folder holding this machine's code location settings and recent plans files, watched so a
/// code location set or a plan noted in another app is used here too; null to not watch it.
/// </param>
/// <param name="PlanningHelp">
/// The languages' planning help, so the open plan knows a member's signature; null for none.
/// </param>
public sealed record OpenSystemPorts(
  ISystemFolderStore Store,
  ICodeLocationSettings CodeLocationSettings,
  IEditLockStore EditLockStore,
  IClock Clock,
  IFolderWatcher FolderWatcher,
  IHeartbeat Heartbeat,
  IRecentPlans RecentPlans,
  IPlanNoteStore NoteStore,
  INoteAuthorFinder NoteAuthorFinder,
  CodeArtifactsPlaces CodeArtifactsPlaces,
  string? SettingsFolderPath = null,
  PlanningHelpFinder? PlanningHelp = null);
