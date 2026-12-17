using VizArchitect.CodePort;
using VizArchitect.Core.Generating;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Generating;

public class ReadPoolTests
{
  private static readonly ItemId CSharpId = ItemId.Parse("csharp");
  private static readonly TimeSpan NoMoreStartWait = TimeSpan.FromMilliseconds(200);

  [Fact]
  public async Task ReadOf_MoreReadsThanTheLimit_NeverRunsMoreThanTheLimitAtOnce()
  {
    // Given
    ControllableCodeReads reads = new ControllableCodeReads();
    ReadPool pool = new ReadPool(reads, 2);
    string[] paths = Enumerable.Range(1, 5).Select(number => PathOf($"P{number}")).ToArray();

    // When
    List<Task<CodeReadResult>> results = paths.Select(path => pool.ReadOf(CSharpId, path, new RecordingProgress<CodeReadProgress>())).ToList();
    await reads.WhenStarted(2);
    await Task.Delay(NoMoreStartWait);
    int startedBeforeAnyEnded = reads.Started.Count;
    for (int finished = 0; finished < paths.Length; finished++)
    {
      await reads.WhenStarted(Math.Min(finished + 2, paths.Length));
      reads.Finish(reads.Started[finished], Empty());
    }

    await Task.WhenAll(results);

    // Then
    Assert.Equal(2, startedBeforeAnyEnded);
    Assert.Equal(2, reads.MostAtOnce);
  }

  [Fact]
  public async Task ReadOf_AReadEnds_TheNextWaitingOneStarts()
  {
    // Given
    ControllableCodeReads reads = new ControllableCodeReads();
    ReadPool pool = new ReadPool(reads, 1);
    Task<CodeReadResult> first = pool.ReadOf(CSharpId, PathOf("First"), new RecordingProgress<CodeReadProgress>());
    Task<CodeReadResult> second = pool.ReadOf(CSharpId, PathOf("Second"), new RecordingProgress<CodeReadProgress>());
    await reads.WhenStarted(1);

    // When
    reads.Finish(PathOf("First"), Empty());
    await reads.WhenStarted(2);
    reads.Finish(PathOf("Second"), Empty());
    await Task.WhenAll(first, second);

    // Then
    Assert.Equal(new[] { PathOf("First"), PathOf("Second") }, reads.Started);
  }

  [Fact]
  public async Task ReadOf_SameAdapterAndPathTwice_ReadsOnce()
  {
    // Given
    ControllableCodeReads reads = new ControllableCodeReads();
    ReadPool pool = new ReadPool(reads, 2);
    CodeReadResult result = Empty();
    reads.AnswerAtOnce(PathOf("Api"), result);

    // When
    Task<CodeReadResult> first = pool.ReadOf(CSharpId, PathOf("Api"), new RecordingProgress<CodeReadProgress>());
    Task<CodeReadResult> second = pool.ReadOf(CSharpId, PathOf("Api"), new RecordingProgress<CodeReadProgress>());
    await Task.WhenAll(first, second);

    // Then
    Assert.Same(first, second);
    Assert.Single(reads.Started);
  }

  private static string PathOf(string project)
  {
    return Path.GetFullPath($"/code/shop/src/{project}/{project}.csproj");
  }

  private static CodeReadResult Empty()
  {
    return new CodeReadResult(Array.Empty<CodeNodeInfo>(), Array.Empty<CodeLinkInfo>(), Array.Empty<string>(), Array.Empty<CodePackageInfo>(), null);
  }
}
