using System.Diagnostics;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.PerformanceTests;

/// <summary>
/// How long Core takes to give the comments list on a system the size of MiRead, with a plan
/// holding many threads. The targets are for a Release build, so run these with
/// <c>-c Release -- xUnit.Explicit=only</c>.
/// </summary>
[Trait("Category", "Performance")]
public class ThreadListTimingTests
{
  private const int ThreadCount = 200;
  private const int TargetsPerWideThread = 5;
  private const string SearchText = "e";

  private static readonly TimeSpan ThreadListTarget = TimeSpan.FromSeconds(3);

  [Fact(Explicit = true)]
  public async Task ThreadList_OnALargeSystemWithManyThreads_TakesThreeSecondsAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    IReadOnlyList<NoteTargetRef> codeNodes = CodeNodesOf(miRead.System);
    await StartThreads(miRead.System, codeNodes);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    IReadOnlyList<ListedThreadDto> threads = miRead.System.ThreadList(CodeGrouping.Namespace);
    stopwatch.Stop();

    // Then
    Assert.Equal(ThreadCount, threads.Count);
    Assert.True(stopwatch.Elapsed <= ThreadListTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {ThreadListTarget.TotalMilliseconds} ms.");
  }

  // Types and members across the whole system, as a comment would name them.
  private static IReadOnlyList<NoteTargetRef> CodeNodesOf(IOpenSystem system)
  {
    FindRequest request = new FindRequest(SearchText, null, true);
    return system.Find(request)
      .Where(found => found.Box is not null)
      .Select(found => NoteTargetRef.ForItem(PlanItemRef.ForBox(ItemKind.Type, found.Box!.Value)))
      .ToList();
  }

  // One thread per node, every tenth on several nodes, spread across the nodes found.
  private static async Task StartThreads(IOpenSystem system, IReadOnlyList<NoteTargetRef> codeNodes)
  {
    int step = Math.Max(1, codeNodes.Count / ThreadCount);
    for (int number = 0; number < ThreadCount; number++)
    {
      int first = (number * step) % codeNodes.Count;
      int targetCount = number % 10 == 0 ? TargetsPerWideThread : 1;
      List<NoteTargetRef> targets = Enumerable.Range(first, targetCount)
        .Select(index => codeNodes[index % codeNodes.Count])
        .Distinct()
        .ToList();
      ThreadPlaceDto place = ThreadPlaceDto.OnItems(targets);
      await system.StartThread(place, "Why?");
    }
  }
}
