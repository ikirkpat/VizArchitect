using System.Diagnostics;
using VizArchitect.Core.Api;

namespace VizArchitect.Core.PerformanceTests;

/// <summary>
/// How long reading MiRead's code takes while every stage and member is reported. The targets are
/// for a Release build, so run these with <c>-c Release -- xUnit.Explicit=only</c>, and with
/// <c>MIREAD_SOURCE</c> set to MiRead's source.
/// </summary>
[Trait("Category", "Performance")]
public class GenerationTimingTests
{
  private static readonly TimeSpan RefreshAllTarget = TimeSpan.FromSeconds(90);

  [Fact(Explicit = true)]
  public async Task RefreshAll_OfMiReadWithEveryReportKept_TakesNinetySecondsAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.OpenWithSource();
    RecordingProgress<GenerationProgressDto> progress = new RecordingProgress<GenerationProgressDto>();

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    await miRead.System.RefreshAllCode(progress);
    stopwatch.Stop();

    // Then
    Assert.Contains(progress.Reports, report => report.MemberName is not null);
    Assert.True(stopwatch.Elapsed <= RefreshAllTarget, $"Took {stopwatch.ElapsedMilliseconds} ms with {progress.Reports.Count} reports; the target is {RefreshAllTarget.TotalSeconds} s.");
  }
}
