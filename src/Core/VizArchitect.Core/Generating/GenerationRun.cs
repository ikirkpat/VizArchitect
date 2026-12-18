using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// One generation run: the read queue, the build units planned along the way, and what each read
/// gave. Reading happens here, before anything changes; <see cref="Apply"/> then makes one change.
/// Each build unit's read starts in the pool as soon as it's queued, so several go at once, but
/// what they read is mapped one at a time in queue order, so the result never depends on which
/// read ends first. When a read reports the projects it references, the ones this run would chain
/// start reading straight away; nothing waits for them, so loops still finish. The run's state is
/// shared with the read threads' reports, under one lock.
/// </summary>
internal sealed class GenerationRun
{
  private readonly OpenSystem openSystem;
  private readonly IReadOnlyList<ICodeAdapter> adapters;
  private readonly ReadPool pool;
  private readonly DateTimeOffset generatedAt;
  private readonly IProgress<GenerationProgressDto> progress;
  private readonly Queue<WorkItem> queue = new Queue<WorkItem>();
  private readonly HashSet<BuildUnitKey> visited = new HashSet<BuildUnitKey>();
  private readonly Dictionary<BuildUnitKey, Task<CodeReadResult>> startedReads = new Dictionary<BuildUnitKey, Task<CodeReadResult>>();
  private readonly Dictionary<ProjectRead, Task<CodeReadResult>> readsByProject = new Dictionary<ProjectRead, Task<CodeReadResult>>();
  private readonly RunCounts counts = new RunCounts();
  private readonly object stateLock = new object();
  private int readsStarted;
  private readonly List<PlannedBuildUnit> planned = new List<PlannedBuildUnit>();
  private readonly List<ReadOutcome> outcomes = new List<ReadOutcome>();
  private readonly HashSet<BuildUnitKey> chained = new HashSet<BuildUnitKey>();
  private readonly RunPackages packages = new RunPackages();

  public GenerationRun(
    OpenSystem openSystem,
    IReadOnlyList<ICodeAdapter> adapters,
    ReadPool pool,
    DateTimeOffset generatedAt,
    IProgress<GenerationProgressDto> progress)
  {
    this.openSystem = openSystem;
    this.adapters = adapters;
    this.pool = pool;
    this.generatedAt = generatedAt;
    this.progress = progress;
  }

  private SoftwareSystem System => openSystem.System;

  /// <summary>
  /// Reads the requested build units and everything they chain to. If anything goes wrong on the
  /// way, every read still going is cancelled, and the error is thrown once they've all stopped.
  /// </summary>
  public async Task ReadAll(IEnumerable<BuildUnitKey> requested)
  {
    try
    {
      await ReadInQueueOrder(requested).ConfigureAwait(false);
    }
    catch (Exception)
    {
      pool.CancelAll();
      await pool.WhenIdle().ConfigureAwait(false);
      throw;
    }
  }

  private async Task ReadInQueueOrder(IEnumerable<BuildUnitKey> requested)
  {
    foreach (BuildUnitKey key in requested)
    {
      BuildUnit buildUnit = BuildUnitAt(key);
      Enqueue(WorkItemOf(buildUnit));
    }

    WorkItem? item = NextQueued();
    while (item is not null)
    {
      ReadOutcome outcome = await OutcomeOf(item).ConfigureAwait(false);
      outcomes.Add(outcome);
      item = NextQueued();
    }
  }

  /// <summary>
  /// Applies everything read as one change, marking the added and chained build units new.
  /// </summary>
  /// <param name="isRefreshAll">Whether the run was a Refresh All.</param>
  /// <exception cref="DomainRuleException">What was read breaks a rule; nothing changed.</exception>
  public void Apply(bool isRefreshAll)
  {
    GenerateCodeChange change = new GenerateCodeChange(planned, outcomes, packages.All(), generatedAt, isRefreshAll);
    openSystem.MarkNew(chained);
    openSystem.Apply(change);
  }

  private WorkItem? NextQueued()
  {
    lock (stateLock)
    {
      if (queue.Count == 0)
      {
        return null;
      }

      return queue.Dequeue();
    }
  }

  // What reading this item gave, once its read (started when it was queued) has ended.
  private async Task<ReadOutcome> OutcomeOf(WorkItem item)
  {
    string? problem = ProblemBeforeReading(item);
    if (problem is not null)
    {
      return ReadOutcome.Failed(item.Key.ComponentId, item.Key.Id, problem);
    }

    CodeReadResult result = await startedReads[item.Key].ConfigureAwait(false);
    if (result.Problem is not null)
    {
      return ReadOutcome.Failed(item.Key.ComponentId, item.Key.Id, result.Problem);
    }

    lock (stateLock)
    {
      return Mapped(item, result);
    }
  }

  // Starts the item's read in the pool, unless it can't be read at all, which counts it as done.
  private void StartRead(WorkItem item)
  {
    if (ProblemBeforeReading(item) is not null)
    {
      counts.AddDone();
      return;
    }

    startedReads[item.Key] = ReadOf(item.LanguageAdapterId!, item.CodePath!, item.Name);
  }

  // The run's read of this project, started now (and counted into the run) if it wasn't already.
  private Task<CodeReadResult> ReadOf(ItemId adapterId, CodePath codePath, string name)
  {
    string fullPath = FullPathOf(codePath);
    ProjectRead project = new ProjectRead(adapterId, fullPath);
    if (readsByProject.TryGetValue(project, out Task<CodeReadResult>? existing))
    {
      return existing;
    }

    readsStarted++;
    counts.Add();

    BuildUnitProgress buildUnitProgress = new BuildUnitProgress(
      progress,
      name,
      readsStarted,
      counts,
      projectPaths => OnProjectsFound(adapterId, projectPaths));

    Task<CodeReadResult> pooled = pool.ReadOf(adapterId, project.FullPath, buildUnitProgress);
    Task<CodeReadResult> read = ReportingWhenEnded(pooled, buildUnitProgress);
    readsByProject[project] = read;
    return read;
  }

  private async Task<CodeReadResult> ReportingWhenEnded(Task<CodeReadResult> read, BuildUnitProgress buildUnitProgress)
  {
    try
    {
      return await read.ConfigureAwait(false);
    }
    finally
    {
      counts.Finish();
      buildUnitProgress.Finished();
    }
  }

  // A read found the projects its code references: start reading each one this run will chain,
  // so it's going by the time the mapping reaches it. Nothing is planned or queued here; the
  // mapping still does that, in queue order.
  private void OnProjectsFound(ItemId finderAdapterId, IReadOnlyList<string> projectPaths)
  {
    lock (stateLock)
    {
      foreach (string projectPath in projectPaths)
      {
        StartEarlyRead(projectPath, finderAdapterId);
      }
    }
  }

  private void StartEarlyRead(string projectPath, ItemId finderAdapterId)
  {
    CodePath? codePath = CodeLocationPaths.Inside(openSystem.CodeLocation!, projectPath);
    if (codePath is null)
    {
      return;
    }

    ProjectOwner owner = OwnerOf(codePath, finderAdapterId);
    if (owner.Planned is not null)
    {
      return;
    }

    if (owner.Existing is null)
    {
      string projectName = Path.GetFileNameWithoutExtension(codePath.Value);
      ReadOf(finderAdapterId, codePath, projectName);
      return;
    }

    WorkItem item = WorkItemOf(owner.Existing);
    bool isChained = WouldChain(owner.Existing, item.Key);
    if (!isChained || ProblemBeforeReading(item) is not null)
    {
      return;
    }

    ReadOf(item.LanguageAdapterId!, item.CodePath!, item.Name);
  }

  private string? ProblemBeforeReading(WorkItem item)
  {
    if (item.LanguageAdapterId is null)
    {
      return CodeGeneration.NoAdapterProblem;
    }

    if (!adapters.Any(adapter => adapter.Id == item.LanguageAdapterId))
    {
      return string.Format(CodeGeneration.UnknownAdapterProblemFormat, item.LanguageAdapterId);
    }

    if (item.CodePath is null)
    {
      return CodeGeneration.NoCodePathProblem;
    }

    if (openSystem.CodeLocation is null)
    {
      return CodeGeneration.NoCodeLocationProblem;
    }

    return null;
  }

  private ReadOutcome Mapped(WorkItem item, CodeReadResult result)
  {
    Dictionary<string, CodeOwner> projectOwners = new Dictionary<string, CodeOwner>();
    List<LinkEnd> sourceReferences = new List<LinkEnd>();
    foreach (string projectPath in result.ProjectReferences)
    {
      CodeOwner owner = OwnerOfProject(projectPath, item);
      projectOwners[projectPath] = owner;
      if (owner.IsBuildUnit)
      {
        sourceReferences.Add(LinkEnd.ForBuildUnit(owner.ComponentId!, owner.BuildUnitId!));
      }
    }

    packages.AddAll(result.Packages);
    ReadMapping mapping = new ReadMapping(item.Key, openSystem.CodeLocation!, projectOwners, packages);
    IReadOnlyList<CodeNode> nodes = mapping.Nodes(result.Nodes, result.Flows);
    IReadOnlyList<Integration> links = mapping.Links(result.Links, result.Nodes);
    bool hasFlows = result.Flows is not null;
    return ReadOutcome.Read(item.Key.ComponentId, item.Key.Id, nodes, links, sourceReferences, hasFlows);
  }

  // The build unit holding a referenced project: one with its code path anywhere in the system,
  // one this run already planned, or a new one planned in the user's component. A project outside
  // the code location can't be a build unit, so it's an external package named after it.
  private CodeOwner OwnerOfProject(string projectPath, WorkItem user)
  {
    CodePath? codePath = CodeLocationPaths.Inside(openSystem.CodeLocation!, projectPath);
    if (codePath is null)
    {
      return CodeOwner.ForPackage(packages.AddLocalProject(projectPath));
    }

    BuildUnitKey key = ExistingOrPlanned(codePath, user);
    return CodeOwner.ForBuildUnit(key.ComponentId, key.Id);
  }

  // The build unit a reported project path is (see OwnerOf), chaining it if it was never
  // generated, or a new one planned now.
  private BuildUnitKey ExistingOrPlanned(CodePath codePath, WorkItem user)
  {
    ProjectOwner owner = OwnerOf(codePath, user.LanguageAdapterId);
    if (owner.Existing is not null)
    {
      BuildUnitKey existingKey = new BuildUnitKey(owner.Existing.ComponentId, owner.Existing.Id);
      if (WouldChain(owner.Existing, existingKey))
      {
        chained.Add(existingKey);
        Enqueue(WorkItemOf(owner.Existing));
      }

      return existingKey;
    }

    if (owner.Planned is not null)
    {
      return new BuildUnitKey(owner.Planned.ComponentId, owner.Planned.Id);
    }

    return Plan(codePath, user);
  }

  // Whether this run chains an existing build unit its code uses: one never generated, and not
  // already in the run.
  private bool WouldChain(BuildUnit buildUnit, BuildUnitKey key)
  {
    return buildUnit.Code?.HasBeenGenerated != true && !visited.Contains(key);
  }

  // Who a reported project path belongs to: a build unit with the same code path, or with a code
  // path its own adapter says is the same project (a TypeScript folder and its package.json),
  // already in the system or planned this run; neither when it's new.
  private ProjectOwner OwnerOf(CodePath codePath, ItemId? finderAdapterId)
  {
    string reportedProject = ProjectOf(codePath, finderAdapterId);
    BuildUnit? existing = System.BuildUnitWithCodePath(codePath)
      ?? System.Components
        .SelectMany(component => component.BuildUnits)
        .FirstOrDefault(buildUnit => IsProject(buildUnit.CodePath, buildUnit.LanguageAdapterId, reportedProject));
    if (existing is not null)
    {
      return new ProjectOwner(existing, null);
    }

    PlannedBuildUnit? alreadyPlanned = planned.FirstOrDefault(candidate => candidate.CodePath == codePath)
      ?? planned.FirstOrDefault(candidate => IsProject(candidate.CodePath, candidate.LanguageAdapterId, reportedProject));
    return new ProjectOwner(null, alreadyPlanned);
  }

  private bool IsProject(CodePath? codePath, ItemId? adapterId, string project)
  {
    if (codePath is null)
    {
      return false;
    }

    return ProjectOf(codePath, adapterId) == project;
  }

  // The project a code path is, as its adapter sees it; the full path itself when it has no adapter
  // or one this run doesn't know.
  private string ProjectOf(CodePath codePath, ItemId? adapterId)
  {
    string fullPath = FullPathOf(codePath);
    ICodeAdapter? adapter = adapters.FirstOrDefault(candidate => candidate.Id == adapterId);
    if (adapter is null)
    {
      return fullPath;
    }

    return adapter.ProjectOf(fullPath);
  }

  private BuildUnitKey Plan(CodePath codePath, WorkItem user)
  {
    ItemId componentId = user.Key.ComponentId;
    Component component = ComponentWithPlanned(componentId);
    string projectName = Path.GetFileNameWithoutExtension(codePath.Value);
    BuildUnitName name = BuildUnitNaming.FreeIdAndName(component, projectName);

    PlannedBuildUnit buildUnit = new PlannedBuildUnit(componentId, name.Id, name.Name, codePath, user.LanguageAdapterId!);
    planned.Add(buildUnit);

    BuildUnitKey key = new BuildUnitKey(componentId, name.Id);
    chained.Add(key);
    Enqueue(new WorkItem(key, name.Name, codePath, buildUnit.LanguageAdapterId));
    return key;
  }

  // The component as it will be once this run's planned build units are added, for naming.
  private Component ComponentWithPlanned(ItemId componentId)
  {
    Component component = System.Components.Single(candidate => candidate.Id == componentId);
    IEnumerable<BuildUnit> plannedHere = planned
      .Where(buildUnit => buildUnit.ComponentId == componentId)
      .Select(buildUnit => new BuildUnit(buildUnit.Id, buildUnit.Name, null, buildUnit.CodePath, componentId));

    return component.WithBuildUnits(component.BuildUnits.Concat(plannedHere).ToList());
  }

  private BuildUnit BuildUnitAt(BuildUnitKey key)
  {
    return System.Components
      .Where(component => component.Id == key.ComponentId)
      .SelectMany(component => component.BuildUnits)
      .Single(buildUnit => buildUnit.Id == key.Id);
  }

  private void Enqueue(WorkItem item)
  {
    lock (stateLock)
    {
      if (!visited.Add(item.Key))
      {
        return;
      }

      queue.Enqueue(item);
      StartRead(item);
    }
  }

  private string FullPathOf(CodePath codePath)
  {
    string combined = Path.Combine(openSystem.CodeLocation!, codePath.Value);
    return Path.GetFullPath(combined);
  }

  private static WorkItem WorkItemOf(BuildUnit buildUnit)
  {
    BuildUnitKey key = new BuildUnitKey(buildUnit.ComponentId, buildUnit.Id);
    return new WorkItem(key, buildUnit.Name, buildUnit.CodePath, buildUnit.LanguageAdapterId);
  }

  private sealed record WorkItem(BuildUnitKey Key, string Name, CodePath? CodePath, ItemId? LanguageAdapterId);

  private sealed record ProjectOwner(BuildUnit? Existing, PlannedBuildUnit? Planned);

  private sealed record ProjectRead(ItemId AdapterId, string FullPath);
}
