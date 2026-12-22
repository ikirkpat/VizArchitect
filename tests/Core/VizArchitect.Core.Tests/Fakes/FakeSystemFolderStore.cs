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
  private readonly Dictionary<string, string> systemFileNamesByFolder = new Dictionary<string, string>();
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
  public void PutSystem(string folderPath, SoftwareSystem system)
  {
    systemsByFolder[folderPath] = system;
    systemFileNamesByFolder[folderPath] = system.Id.Value + SystemFileFormat.Extension;
  }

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
  /// The system file in this folder: <c>&lt;folder&gt;/&lt;system-id&gt;.vas</c>, named after the ID of
  /// the system as it was put there or last saved with its system file written.
  /// </summary>
  public string SystemFileIn(string folderPath)
  {
    if (SystemFileFailure is not null)
    {
      throw SystemFileFailure;
    }

    string fileName = systemFileNamesByFolder[folderPath];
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

  /// <summary>
  /// The ID and choice of the system put in this folder. It reads the system file, so it fails
  /// with <see cref="LoadFailure"/> as a load does.
  /// </summary>
  public Task<CodeArtifactsChoice> CodeArtifactsChoiceIn(string folderPath)
  {
    if (SystemFileFailure is not null)
    {
      throw SystemFileFailure;
    }

    if (LoadFailure is not null)
    {
      throw LoadFailure;
    }

    SoftwareSystem system = systemsByFolder[folderPath];
    CodeArtifactsChoice choice = new CodeArtifactsChoice(system.Id, system.CodeArtifactsStorage);
    return Task.FromResult(choice);
  }

  /// <summary>
  /// What each folder holds, as a test sets it; a folder not set holds nothing.
  /// </summary>
  public Dictionary<string, CodeArtifactsHeld> HeldByFolder { get; } = new Dictionary<string, CodeArtifactsHeld>();

  /// <summary>
  /// The size of each folder's code artifacts, as a test sets it; a folder not set has none.
  /// </summary>
  public Dictionary<string, long> SizeByFolder { get; } = new Dictionary<string, long>();

  /// <summary>
  /// The code artifact moves asked for, in order: from, then to.
  /// </summary>
  public List<(string From, string To)> Moves { get; } = new List<(string From, string To)>();

  /// <summary>
  /// When set, moving code artifacts throws it.
  /// </summary>
  public Exception? MoveFailure { get; set; }

  /// <summary>
  /// The folders whose code artifacts were deleted, in order.
  /// </summary>
  public List<string> Deletes { get; } = new List<string>();

  /// <summary>
  /// What a test set this folder to hold.
  /// </summary>
  public Task<CodeArtifactsHeld> CodeArtifactsHeldIn(string folderPath)
  {
    CodeArtifactsHeld held = HeldByFolder.GetValueOrDefault(folderPath, new CodeArtifactsHeld(false, null));
    return Task.FromResult(held);
  }

  /// <summary>
  /// What a test set this folder's size to.
  /// </summary>
  public long CodeArtifactsSize(string folderPath) => SizeByFolder.GetValueOrDefault(folderPath);

  /// <summary>
  /// Records the move; the destination then holds what the source did, and the source nothing.
  /// </summary>
  public void MoveCodeArtifacts(string fromFolder, string toFolder)
  {
    if (MoveFailure is not null)
    {
      throw MoveFailure;
    }

    Moves.Add((fromFolder, toFolder));
    if (HeldByFolder.Remove(fromFolder, out CodeArtifactsHeld? held))
    {
      HeldByFolder[toFolder] = held;
    }
  }

  /// <summary>
  /// Records the delete; the folder then holds nothing.
  /// </summary>
  public void DeleteCodeArtifacts(string folderPath)
  {
    Deletes.Add(folderPath);
    HeldByFolder.Remove(folderPath);
    SizeByFolder.Remove(folderPath);
  }

  /// <inheritdoc />
  public FolderStamp StampOf(SystemPlaces places, IReadOnlyCollection<string> planFiles)
  {
    if (stamps.Count > 0)
    {
      lastStamp = stamps.Dequeue();
    }

    return lastStamp;
  }

  /// <inheritdoc />
  public Task<SoftwareSystem> Load(SystemPlaces places)
  {
    LoadCount++;
    if (LoadFailure is not null)
    {
      throw LoadFailure;
    }

    return Task.FromResult(systemsByFolder[places.SystemFolder]);
  }

  /// <inheritdoc />
  public Task Save(
    SoftwareSystem system,
    SystemPlaces places,
    IReadOnlyCollection<ItemRef> filesToWrite,
    IReadOnlyCollection<ItemRef> filesToDelete)
  {
    if (SaveFailure is not null)
    {
      throw SaveFailure;
    }

    SaveCall call = new SaveCall(system, places.SystemFolder, filesToWrite.ToList(), filesToDelete.ToList(), places);
    saveCalls.Add(call);
    if (filesToWrite.Contains(ItemRef.TheSystem))
    {
      systemFileNamesByFolder[places.SystemFolder] = system.Id.Value + SystemFileFormat.Extension;
    }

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
    IReadOnlyList<ItemRef> FilesToDelete,
    SystemPlaces Places);
}
