using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.CodeSpots;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// What the reads need (the system shown, its code maps, method flows, link targets, finds, plans
/// and threads), copied from the open system as it is at one moment, inside a write. Nothing in it
/// changes once it's taken, so reads are safe from any thread while a write runs on another. Its
/// code index and spot finder are built on first use, once.
/// </summary>
internal sealed class ReadSnapshot
{
  private readonly Lazy<CodeIndex> index;
  private readonly Lazy<CodeSpotFinder> spots;
  private readonly Lazy<IReadOnlyList<NoteThread>> resolvedThreads;

  private ReadSnapshot(
    SoftwareSystem shown,
    PlannedSystem? planned,
    IReadOnlyCollection<BuildUnitKey> markedNew,
    string? codeLocation,
    IDiskProbe disk,
    PlanThreads threads,
    IReadOnlyList<Plan> plans,
    string? folderPath,
    string? codeArtifactsFolder,
    string proposedCodeArtifactsFolder)
  {
    Shown = shown;
    CodeArtifactsFolder = codeArtifactsFolder;
    ProposedCodeArtifactsFolder = proposedCodeArtifactsFolder;
    Plans = plans;
    FolderPath = folderPath;
    Planned = planned;
    MarkedNew = markedNew;
    index = new Lazy<CodeIndex>(() => new CodeIndex(shown), LazyThreadSafetyMode.ExecutionAndPublication);
    spots = new Lazy<CodeSpotFinder>(() => new CodeSpotFinder(shown, Index, codeLocation, disk), LazyThreadSafetyMode.ExecutionAndPublication);
    resolvedThreads = new Lazy<IReadOnlyList<NoteThread>>(() => Resolver.Resolve(threads.All), LazyThreadSafetyMode.ExecutionAndPublication);
  }

  /// <summary>The system as shown: the open plan's planned system, or a copy of the system.</summary>
  public SoftwareSystem Shown { get; }

  /// <summary>The open plan's planned system, or null with no plan open.</summary>
  public PlannedSystem? Planned { get; }

  /// <summary>The build units generating marked new.</summary>
  public IReadOnlyCollection<BuildUnitKey> MarkedNew { get; }

  /// <summary>The system's plans, as they were when it was taken.</summary>
  public IReadOnlyList<Plan> Plans { get; }

  /// <summary>The system folder when it was taken, or null for a system never saved.</summary>
  public string? FolderPath { get; }

  /// <summary>The folder on this machine the system's code artifacts are saved in, or null when they're in its files.</summary>
  public string? CodeArtifactsFolder { get; }

  /// <summary>The folder on this machine its code artifacts would be saved in if they were kept here.</summary>
  public string ProposedCodeArtifactsFolder { get; }

  /// <summary>The shown system's code, indexed.</summary>
  public CodeIndex Index => index.Value;

  /// <summary>Finds where each code map box's code is on this machine.</summary>
  public CodeSpotFinder Spots => spots.Value;

  /// <summary>Looks up threads' nodes and lines in the shown system.</summary>
  public ThreadResolver Resolver => new ThreadResolver(Shown, Index);

  /// <summary>The open plan's threads that aren't out of date, each with only its targets found now.</summary>
  public IReadOnlyList<NoteThread> ResolvedThreads => resolvedThreads.Value;

  /// <summary>
  /// Takes a snapshot of the open system as it is now. Call it on the thread that changes the
  /// open system.
  /// </summary>
  public static ReadSnapshot Of(OpenSystem openSystem, IDiskProbe disk)
  {
    PlannedSystem? planned = openSystem.PlannedView;
    SoftwareSystem shown = planned?.Shown ?? openSystem.System.Snapshot();
    List<BuildUnitKey> markedNew = openSystem.MarkedNew.ToList();
    PlanThreads threads = openSystem.Notes.Threads;
    List<Plan> plans = openSystem.System.Plans.ToList();
    return new ReadSnapshot(shown, planned, markedNew, openSystem.CodeLocation, disk, threads, plans, openSystem.FolderPath, openSystem.CodeArtifactsFolder, openSystem.ProposedCodeArtifactsFolder);
  }
}
