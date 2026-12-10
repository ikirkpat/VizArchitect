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
  private static readonly TimeSpan MoveTarget = TimeSpan.FromMilliseconds(1000);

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

  [Fact(Explicit = true)]
  public async Task MoveCodeNodeToAnotherBuildUnit_ThenCodeMapFor_TakesOneSecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    CodeBoxRef type = MiReadCopy.SisService;
    CodeBoxRef coreApi = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(MiReadCopy.CoreComponentId, MiReadCopy.CoreApiBuildUnitId));
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(coreApi), Array.Empty<CodeBoxRef>(), false);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    miRead.System.MoveCodeNode(type, coreApi);
    CodeMapDto map = miRead.System.CodeMapFor(request);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(map.Boxes);
    Assert.True(stopwatch.Elapsed <= MoveTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MoveTarget.TotalMilliseconds} ms.");
  }
}
