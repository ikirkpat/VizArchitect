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
  private readonly List<string> readPaths = new List<string>();

  public ItemId Id { get; set; } = ItemId.Parse("csharp");

  public string Name { get; set; } = "C#";

  /// <summary>Every path read, in order.</summary>
  public IReadOnlyList<string> ReadPaths => readPaths;

  /// <summary>When set, each read waits for it before answering.</summary>
  public TaskCompletionSource? Gate { get; set; }

  public void Script(string fullPath, CodeReadResult result)
  {
    results[fullPath] = result;
  }

  public async Task<CodeReadResult> Read(string projectFilePath)
  {
    readPaths.Add(projectFilePath);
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
