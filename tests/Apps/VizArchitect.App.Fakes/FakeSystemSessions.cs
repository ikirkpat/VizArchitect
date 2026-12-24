using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Fakes;

/// <summary>
/// Starts and opens <see cref="FakeOpenSystem"/>s for the app's tests. Systems are put by their
/// system file, and folder checks are queued by the test.
/// </summary>
public sealed class FakeSystemSessions : ISystemSessions
{
  /// <summary>The reason a blank name is refused.</summary>
  public const string BlankNameReason = "A name can't be blank.";

  private readonly Queue<FolderCheckDto> folderChecks = new Queue<FolderCheckDto>();
  private readonly Dictionary<string, FakeOpenSystem> systemsByFile = new Dictionary<string, FakeOpenSystem>();
  private readonly Dictionary<string, PlanFileDto> planFilesByPath = new Dictionary<string, PlanFileDto>();
  private readonly List<FakeOpenSystem> created = new List<FakeOpenSystem>();
  private readonly List<string?> openedEditorIds = new List<string?>();
  private readonly Dictionary<string, string> sessionsBySystemFile = new Dictionary<string, string>();
  private readonly List<string> endedSessions = new List<string>();
  private int sessionCount;
  private Exception? openFailure;
  private Exception? systemFileInFailure;
  private Exception? copyFailure;
  private TaskCompletionSource? heldOpens;

  /// <summary>
  /// Every system started with <see cref="CreateNew"/>, in order.
  /// </summary>
  public IReadOnlyList<FakeOpenSystem> Created => created;

  /// <summary>
  /// The editor ID every <see cref="Open"/> was given, in order.
  /// </summary>
  public IReadOnlyList<string?> OpenedEditorIds => openedEditorIds;

  /// <summary>
  /// The token of the session going on each system file.
  /// </summary>
  public IReadOnlyDictionary<string, string> SessionsBySystemFile => sessionsBySystemFile;

  /// <summary>
  /// Every session ended, in order.
  /// </summary>
  public IReadOnlyList<string> EndedSessions => endedSessions;

  /// <summary>
  /// Queues the answer to the next folder check. With none queued, every folder is usable.
  /// </summary>
  public void AnswerFolderCheck(FolderCheckDto answer) => folderChecks.Enqueue(answer);

  /// <summary>
  /// Puts a saved system at a system file, for <see cref="Open"/> to hand back and
  /// <see cref="SystemFileIn"/> to find.
  /// </summary>
  public void PutSystem(string systemFilePath, FakeOpenSystem openSystem) => systemsByFile[systemFilePath] = openSystem;

  /// <summary>
  /// Puts a plan file at a path, for <see cref="PlanFileOf"/> to read.
  /// </summary>
  public void PutPlanFile(string planFilePath, PlanFileDto planFile) => planFilesByPath[planFilePath] = planFile;

  /// <summary>
  /// Makes the next <see cref="Open"/> (or <see cref="SystemNameIn"/>, which comes first when the
  /// desktop opens a system) throw this exception.
  /// </summary>
  public void FailOpenWith(Exception exception) => openFailure = exception;

  /// <summary>
  /// Makes every <see cref="Open"/> wait until <see cref="ReleaseOpens"/>, so a test can see what
  /// a screen shows while a system opens.
  /// </summary>
  public void HoldOpens() => heldOpens = new TaskCompletionSource();

  /// <summary>
  /// Lets the opens held by <see cref="HoldOpens"/> finish.
  /// </summary>
  public void ReleaseOpens() => heldOpens?.SetResult();

  /// <summary>
  /// Makes the next <see cref="SystemFileIn"/> throw this exception.
  /// </summary>
  public void FailSystemFileInWith(Exception exception) => systemFileInFailure = exception;

  /// <summary>
  /// Makes every <see cref="CopyPlan"/> throw this exception, as Core does when it refuses a copy.
  /// </summary>
  public void FailCopyWith(Exception exception) => copyFailure = exception;

  /// <inheritdoc />
  public FolderCheckDto CheckFolder(string folderPath)
  {
    if (folderChecks.Count == 0)
    {
      return new FolderCheckDto(true, null);
    }

    return folderChecks.Dequeue();
  }

  /// <summary>
  /// The one system file put in the folder; none or several throws, as Core does.
  /// </summary>
  public string SystemFileIn(string folderPath)
  {
    if (systemFileInFailure is not null)
    {
      Exception failure = systemFileInFailure;
      systemFileInFailure = null;
      throw failure;
    }

    List<string> systemFiles = systemsByFile.Keys
      .Where(systemFilePath => Path.GetDirectoryName(systemFilePath) == folderPath)
      .ToList();

    if (systemFiles.Count != 1)
    {
      throw new SystemFolderException($"The folder {folderPath} holds {systemFiles.Count} system files.");
    }

    return systemFiles[0];
  }

  /// <summary>
  /// The plan file put at the path; a path with none put isn't a plan file.
  /// </summary>
  public Task<PlanFileDto> PlanFileOf(string planFilePath)
  {
    if (!planFilesByPath.TryGetValue(planFilePath, out PlanFileDto? planFile))
    {
      throw new SystemFolderException($"There's no plan file {planFilePath}.");
    }

    return Task.FromResult(planFile);
  }

  /// <summary>
  /// Each plan copy asked for, in order.
  /// </summary>
  public List<PlanCopy> Copies { get; } = new List<PlanCopy>();

  /// <summary>
  /// Records the copy; a source with no plan file put isn't a plan file.
  /// </summary>
  public Task CopyPlan(string sourcePlanFile, string target, bool overwrite)
  {
    if (copyFailure is not null)
    {
      throw copyFailure;
    }

    if (!planFilesByPath.ContainsKey(sourcePlanFile))
    {
      throw new SystemFolderException($"There's no plan file {sourcePlanFile}.");
    }

    Copies.Add(new PlanCopy(sourcePlanFile, target, overwrite));
    return Task.CompletedTask;
  }

  /// <summary>
  /// The name of the system put at the file. When the next open is set to fail, this fails
  /// instead, as reading a bad file would, and uses the failure up.
  /// </summary>
  public Task<string> SystemNameIn(string systemFilePath)
  {
    if (openFailure is not null)
    {
      Exception failure = openFailure;
      openFailure = null;
      throw failure;
    }

    string name = systemsByFile[systemFilePath].Current.Name;
    return Task.FromResult(name);
  }

  /// <inheritdoc />
  public IOpenSystem CreateNew(string idText, string name, string? description)
  {
    ItemId id = ItemId.Parse(idText);
    if (string.IsNullOrWhiteSpace(name))
    {
      throw new DomainRuleException(BlankNameReason);
    }

    SystemDto system = new SystemDto(id, name, description, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    FakeOpenSystem openSystem = new FakeOpenSystem(system, null, true);
    created.Add(openSystem);
    return openSystem;
  }

  /// <inheritdoc />
  public async Task<IOpenSystem> Open(string systemFilePath, string? editorId)
  {
    openedEditorIds.Add(editorId);
    if (openFailure is not null)
    {
      Exception failure = openFailure;
      openFailure = null;
      throw failure;
    }

    if (heldOpens is not null)
    {
      await heldOpens.Task;
    }

    return systemsByFile[systemFilePath];
  }

  /// <summary>
  /// Starts a session on a system file put here, with the token <c>session-1</c>, then
  /// <c>session-2</c>, and so on. A system with another app's lock refuses, as Core does.
  /// </summary>
  public Task<string> StartEditSession(string systemFilePath)
  {
    FakeOpenSystem openSystem = systemsByFile[systemFilePath];
    EditLockDto? editLock = openSystem.EditLock;
    if (editLock is not null && !editLock.IsMine)
    {
      string holder = FakeOpenSystem.HolderNameOf(editLock.Holder);
      throw new EditLockedException(FakeOpenSystem.LockedReason, holder, editLock.Since, editLock.Machine);
    }

    sessionCount++;
    string token = $"session-{sessionCount}";
    sessionsBySystemFile[systemFilePath] = token;
    return Task.FromResult(token);
  }

  /// <inheritdoc />
  public void EndEditSession(string systemFilePath, string sessionId)
  {
    endedSessions.Add(sessionId);
    sessionsBySystemFile.Remove(systemFilePath);
  }

  /// <summary>
  /// One plan copy asked for.
  /// </summary>
  public sealed record PlanCopy(string SourcePlanFile, string Target, bool Overwrite);
}
