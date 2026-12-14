using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// A language adapter that hands back scripted results per project path, and records every path
/// it read.
/// </summary>
public sealed class FakeCodeAdapter : ICodeAdapter
{
  public const string UnscriptedProblem = "Nothing is scripted for this path.";

  private readonly Dictionary<string, CodeReadResult> results = new Dictionary<string, CodeReadResult>();
  private readonly Dictionary<string, IReadOnlyList<CodeReadProgress>> progressByPath =
    new Dictionary<string, IReadOnlyList<CodeReadProgress>>();
  private readonly List<string> readPaths = new List<string>();

  public ItemId Id { get; set; } = ItemId.Parse("csharp");

  public string Name { get; set; } = "C#";

  public CodeGrouping NaturalGrouping { get; set; } = CodeGrouping.Namespace;

  /// <summary>Every path read, in order.</summary>
  public IReadOnlyList<string> ReadPaths => readPaths;

  /// <summary>When set, each read waits for it before answering.</summary>
  public TaskCompletionSource? Gate { get; set; }

  public void Script(string fullPath, CodeReadResult result)
  {
    results[fullPath] = result;
  }

  /// <summary>Scripts the reports a read of this path makes, in order, before it answers.</summary>
  public void ScriptProgress(string fullPath, params CodeReadProgress[] reports)
  {
    progressByPath[fullPath] = reports;
  }

  public async Task<CodeReadResult> Read(string projectFilePath, IProgress<CodeReadProgress> progress)
  {
    readPaths.Add(projectFilePath);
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
}
