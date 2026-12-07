using VizArchitect.Domain.Common;
using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Records what each save was sent, and hands back whatever the test set up for checks and loads.
/// </summary>
public sealed class FakeSystemFolderStore : ISystemFolderStore
{
  private readonly List<SaveCall> saveCalls = new List<SaveCall>();
  private readonly Dictionary<string, SoftwareSystem> systemsByFolder = new Dictionary<string, SoftwareSystem>();
  private readonly Queue<FolderCheck> folderCheckAnswers = new Queue<FolderCheck>();
  private readonly Queue<FolderStamp> stamps = new Queue<FolderStamp>();
  private FolderStamp lastStamp = FolderStamp.Empty;

  /// <summary>
  /// Every save, in order.
  /// </summary>
  public IReadOnlyList<SaveCall> SaveCalls => saveCalls;

  /// <summary>
  /// How many times <see cref="Load"/> was called.
  /// </summary>
  public int LoadCount { get; private set; }

  /// <summary>
  /// When set, every save throws this.
  /// </summary>
  public Exception? SaveFailure { get; set; }

  /// <summary>
  /// When set, every load throws this.
  /// </summary>
  public Exception? LoadFailure { get; set; }

  /// <summary>
  /// When set, finding or checking a system file throws this.
  /// </summary>
  public Exception? SystemFileFailure { get; set; }

  /// <summary>
  /// Queues the answer to the next folder check. With nothing queued, every folder is usable.
  /// </summary>
  public void AnswerFolderCheck(FolderCheck answer) => folderCheckAnswers.Enqueue(answer);

  /// <summary>
  /// Queues the answers to the next stamps, in order. Once they run out, the last one is given
  /// again; with none ever queued, every stamp is <see cref="FolderStamp.Empty"/>.
  /// </summary>
  public void ScriptStamps(params FolderStamp[] answers)
  {
    foreach (FolderStamp answer in answers)
    {
      stamps.Enqueue(answer);
    }
  }

  /// <summary>
  /// Makes <see cref="Load"/> return this system for this folder.
  /// </summary>
  public void PutSystem(string folderPath, SoftwareSystem system) => systemsByFolder[folderPath] = system;

  /// <summary>
  /// What <see cref="PlanFileOf"/> gives for each plan file path, set by a test.
  /// </summary>
  public Dictionary<string, SavedPlanFile> PlanFiles { get; } = new Dictionary<string, SavedPlanFile>();

  /// <inheritdoc />
  public Task<SavedPlanFile> PlanFileOf(string planFilePath)
  {
    if (!PlanFiles.TryGetValue(planFilePath, out SavedPlanFile? planFile))
    {
      throw new SystemFolderException($"There's no plan file {planFilePath}.");
    }

    return Task.FromResult(planFile);
  }

  /// <summary>
  /// The plan in each plan file path, for <see cref="LoadPlanFile"/>, set by a test with
  /// <see cref="PutPlanFile"/>.
  /// </summary>
  public Dictionary<string, Plan> LoadablePlanFiles { get; } = new Dictionary<string, Plan>();

  /// <summary>
  /// Puts a plan in a file at a full path, for <see cref="LoadPlanFile"/> to read, with its place
  /// set to that file.
  /// </summary>
  public void PutPlanFile(string planFilePath, Plan plan)
  {
    PlanPlace place = PlanPlace.AtFile(planFilePath);
    LoadablePlanFiles[planFilePath] = plan.WithPlace(place);
  }

  /// <inheritdoc />
  public Task<Plan> LoadPlanFile(string planFilePath)
  {
    if (!LoadablePlanFiles.TryGetValue(planFilePath, out Plan? plan))
    {
      throw new SystemFolderException($"There's no plan file {planFilePath}.");
    }

    return Task.FromResult(plan);
  }

  /// <summary>
  /// Each copy made, in order.
  /// </summary>
  public List<PlanCopy> Copies { get; } = new List<PlanCopy>();

  /// <summary>
  /// The plan files in plans folders, by full path, with the ID each holds, for
  /// <see cref="PlanIdsIn"/>.
  /// </summary>
  public Dictionary<string, ItemId> PlansFolderFiles { get; } = new Dictionary<string, ItemId>();

  /// <inheritdoc />
  public Task CopyPlanFile(string sourcePlanFile, string targetPlanFile, bool overwrite)
  {
    Copies.Add(new PlanCopy(sourcePlanFile, targetPlanFile, overwrite));
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task<IReadOnlyDictionary<string, ItemId>> PlanIdsIn(string plansFolder)
  {
    IReadOnlyDictionary<string, ItemId> planIds = PlansFolderFiles
      .Where(file => Path.GetDirectoryName(file.Key) == plansFolder)
      .ToDictionary(file => file.Key, file => file.Value);
    return Task.FromResult(planIds);
  }

  /// <inheritdoc />
  public FolderCheck CheckFolder(string folderPath)
  {
    if (folderCheckAnswers.Count == 0)
    {
      return FolderCheck.Usable();
    }

    return folderCheckAnswers.Dequeue();
  }

  /// <summary>
  /// The system file of the system put in this folder: <c>&lt;folder&gt;/&lt;system-id&gt;.vas</c>.
  /// </summary>
  public string SystemFileIn(string folderPath)
  {
    if (SystemFileFailure is not null)
    {
      throw SystemFileFailure;
    }

    string fileName = systemsByFolder[folderPath].Id.Value + SystemFileFormat.Extension;
    return Path.Combine(folderPath, fileName);
  }

  /// <summary>
  /// The folder the system file is in.
  /// </summary>
  public string FolderOf(string systemFilePath)
  {
    if (SystemFileFailure is not null)
    {
      throw SystemFileFailure;
    }

    return Path.GetDirectoryName(systemFilePath)!;
  }

  /// <summary>
  /// The name of the system put in this folder.
  /// </summary>
  public Task<string> SystemNameIn(string folderPath)
  {
    if (SystemFileFailure is not null)
    {
      throw SystemFileFailure;
    }

    return Task.FromResult(systemsByFolder[folderPath].Name);
  }

  /// <inheritdoc />
  public FolderStamp StampOf(string folderPath, IReadOnlyCollection<string> planFiles)
  {
    if (stamps.Count > 0)
    {
      lastStamp = stamps.Dequeue();
    }

    return lastStamp;
  }

  /// <inheritdoc />
  public Task<SoftwareSystem> Load(string folderPath)
  {
    LoadCount++;
    if (LoadFailure is not null)
    {
      throw LoadFailure;
    }

    return Task.FromResult(systemsByFolder[folderPath]);
  }

  /// <inheritdoc />
  public Task Save(
    SoftwareSystem system,
    string folderPath,
    IReadOnlyCollection<ItemRef> filesToWrite,
    IReadOnlyCollection<ItemRef> filesToDelete)
  {
    if (SaveFailure is not null)
    {
      throw SaveFailure;
    }

    SaveCall call = new SaveCall(system, folderPath, filesToWrite.ToList(), filesToDelete.ToList());
    saveCalls.Add(call);
    return Task.CompletedTask;
  }

  /// <summary>
  /// One plan file copied.
  /// </summary>
  public sealed record PlanCopy(string SourcePlanFile, string TargetPlanFile, bool Overwrite);

  /// <summary>
  /// What one save was sent.
  /// </summary>
  public sealed record SaveCall(
    SoftwareSystem System,
    string FolderPath,
    IReadOnlyList<ItemRef> FilesToWrite,
    IReadOnlyList<ItemRef> FilesToDelete);
}
