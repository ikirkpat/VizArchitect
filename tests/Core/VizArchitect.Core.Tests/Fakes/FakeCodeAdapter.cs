using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// A language adapter that hands back scripted results per project path, and records every path
/// it read. Safe for several reads at once.
/// </summary>
public sealed class FakeCodeAdapter : ICodeAdapter
{
  public const string UnscriptedProblem = "Nothing is scripted for this path.";

  /// <summary>The id a fake adapter has when it's made without one.</summary>
  public static readonly ItemId CSharpLanguageId = ItemId.Parse("csharp");

  /// <summary>The id of the fake language that groups its code by folder.</summary>
  public static readonly ItemId FolderLanguageId = ItemId.Parse("folders");

  private readonly Dictionary<string, CodeReadResult> results = new Dictionary<string, CodeReadResult>();
  private readonly Dictionary<string, IReadOnlyList<CodeReadProgress>> progressByPath =
    new Dictionary<string, IReadOnlyList<CodeReadProgress>>();
  private readonly List<string> readPaths = new List<string>();
  private readonly object readsLock = new object();
  private readonly Dictionary<string, string> projectsByPath = new Dictionary<string, string>();

  /// <summary>Makes an adapter with the given id and natural grouping, or the C# defaults.</summary>
  public FakeCodeAdapter(ItemId? id = null, CodeGrouping naturalGrouping = CodeGrouping.Namespace)
  {
    Id = id ?? CSharpLanguageId;
    NaturalGrouping = naturalGrouping;
  }

  /// <summary>Makes the fake language that groups its code by folder.</summary>
  public static FakeCodeAdapter FolderLanguage()
  {
    return new FakeCodeAdapter(FolderLanguageId, CodeGrouping.Folder);
  }

  public ItemId Id { get; set; }

  public string Name { get; set; } = "C#";

  public CodeGrouping NaturalGrouping { get; }

  /// <summary>Every path read, in the order the reads started.</summary>
  public IReadOnlyList<string> ReadPaths
  {
    get
    {
      lock (readsLock)
      {
        return readPaths.ToList();
      }
    }
  }

  /// <summary>When set, every read throws it instead of answering.</summary>
  public Exception? Failure { get; set; }

  /// <summary>When set, each read blocks its thread until it's set, before doing anything else.</summary>
  public ManualResetEventSlim? Blocker { get; set; }

  /// <summary>When set, each read waits for it before answering.</summary>
  public TaskCompletionSource? Gate { get; set; }

  public void Script(string fullPath, CodeReadResult result)
  {
    results[fullPath] = result;
  }

  /// <summary>Scripts the project <see cref="ProjectOf"/> gives for this path.</summary>
  public void ScriptProject(string fullPath, string project)
  {
    projectsByPath[fullPath] = project;
  }

  /// <summary>Scripts the reports a read of this path makes, in order, before it answers.</summary>
  public void ScriptProgress(string fullPath, params CodeReadProgress[] reports)
  {
    progressByPath[fullPath] = reports;
  }

  public async Task<CodeReadResult> Read(string projectFilePath, IProgress<CodeReadProgress> progress, CancellationToken cancel)
  {
    Blocker?.Wait();
    lock (readsLock)
    {
      readPaths.Add(projectFilePath);
    }

    if (Failure is not null)
    {
      throw Failure;
    }

    if (progressByPath.TryGetValue(projectFilePath, out IReadOnlyList<CodeReadProgress>? reports))
    {
      foreach (CodeReadProgress report in reports)
      {
        progress.Report(report);
      }
    }

    if (Gate is not null)
    {
      await Gate.Task;
    }

    if (results.TryGetValue(projectFilePath, out CodeReadResult? result))
    {
      return result;
    }

    return CodeReadResult.WithProblem(UnscriptedProblem);
  }

  /// <summary>The scripted project for this path, or the path itself.</summary>
  public string ProjectOf(string fullPath)
  {
    if (projectsByPath.TryGetValue(fullPath, out string? project))
    {
      return project;
    }

    return fullPath;
  }
}
