using System.Diagnostics;
using VizArchitect.Core.Api;

namespace VizArchitect.Core.PerformanceTests;

/// <summary>
/// How long Core takes to check and make a code item's move on a system the size of MiRead, with
/// a plan open. The targets are for a Release build, so run these with
/// <c>-c Release -- xUnit.Explicit=only</c>.
/// </summary>
[Trait("Category", "Performance")]
public class CodeMoveTimingTests
{
  private static readonly TimeSpan MoveTargetsTarget = TimeSpan.FromMilliseconds(500);

  [Fact(Explicit = true)]
  public async Task CodeMoveTargetsFor_ATypeInMiRead_TakesHalfASecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    CodeBoxRef type = MiReadCopy.SisService;
    miRead.System.CodeMoveTargetsFor(type);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    CodeMoveTargetsDto targets = miRead.System.CodeMoveTargetsFor(type);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(targets.RefusedReasons);
    Assert.True(stopwatch.Elapsed <= MoveTargetsTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MoveTargetsTarget.TotalMilliseconds} ms.");
  }
}
