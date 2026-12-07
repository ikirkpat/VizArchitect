using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// <see cref="ISystemSessions"/> over Core's <see cref="SystemSessions"/>: each system it starts or
/// opens is handed back as an <see cref="OpenSystemApi"/>.
/// </summary>
public sealed class SystemSessionsApi : ISystemSessions
{
  private readonly SystemSessions sessions;
  private readonly IReadOnlyList<ICodeAdapter> codeAdapters;
  private readonly IDiskProbe disk;
  private readonly PlanningHelpFinder planningHelp;

  /// <summary>
  /// Wraps Core's sessions.
  /// </summary>
  /// <param name="sessions">Core's sessions.</param>
  /// <param name="codeAdapters">Every language adapter build units can use.</param>
  /// <param name="disk">What's on this machine's disk, for where each code map box's code is.</param>
  /// <param name="planningHelp">Finds each build unit's language help for planning code.</param>
  public SystemSessionsApi(SystemSessions sessions, IEnumerable<ICodeAdapter> codeAdapters, IDiskProbe disk, PlanningHelpFinder planningHelp)
  {
    this.sessions = sessions;
    this.codeAdapters = codeAdapters.ToList();
    this.disk = disk;
    this.planningHelp = planningHelp;
  }

  /// <inheritdoc />
  public FolderCheckDto CheckFolder(string folderPath)
  {
    FolderCheck check = sessions.CheckFolder(folderPath);
    return new FolderCheckDto(check.IsUsable, check.Reason);
  }

  /// <inheritdoc />
  public IOpenSystem CreateNew(string idText, string name, string? description)
  {
    OpenSystem openSystem = sessions.CreateNew(idText, name, description);
    return new OpenSystemApi(openSystem, codeAdapters, disk, planningHelp);
  }

  /// <inheritdoc />
  public async Task<IOpenSystem> Open(string systemFilePath, string? editorId)
  {
    OpenSystem openSystem = await sessions.Open(systemFilePath, editorId);
    return new OpenSystemApi(openSystem, codeAdapters, disk, planningHelp);
  }

  /// <inheritdoc />
  public string SystemFileIn(string folderPath) => sessions.SystemFileIn(folderPath);

  /// <inheritdoc />
  public Task<string> SystemNameIn(string systemFilePath) => sessions.SystemNameIn(systemFilePath);

  /// <inheritdoc />
  public async Task<PlanFileDto> PlanFileOf(string planFilePath)
  {
    SavedPlanFile planFile = await sessions.PlanFileOf(planFilePath);
    return new PlanFileDto(planFile.SystemFilePath, planFile.PlanId, planFile.Title, planFile.IsSystemFileFound);
  }

  /// <inheritdoc />
  public Task CopyPlan(string sourcePlanFile, string target, bool overwrite) => sessions.CopyPlan(sourcePlanFile, target, overwrite);

  /// <inheritdoc />
  public Task<string> StartEditSession(string systemFilePath) => sessions.StartEditSession(systemFilePath);

  /// <inheritdoc />
  public void EndEditSession(string systemFilePath, string sessionId) => sessions.EndEditSession(systemFilePath, sessionId);
}
