using System.Diagnostics;
using VizArchitect.CodePort.TypeScript;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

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

  private static readonly TimeSpan TypeScriptFrontendTarget = TimeSpan.FromSeconds(30);

  private static readonly ItemId ReactFrontendId = ItemId.Parse("react-frontend");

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

  [Fact(Explicit = true)]
  public async Task Generate_OfMiReadsTypeScriptFrontend_TakesThirtySecondsAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.OpenWithSource();
    miRead.System.ClosePlan();
    miRead.System.AddBuildUnit(
      MiReadCopy.FrontendComponentId,
      ReactFrontendId,
      "React Frontend",
      null,
      CodePath.Parse("src/MiRead/ReactFrontend"),
      TypeScriptCodeAdapter.AdapterId);
    RecordingProgress<GenerationProgressDto> progress = new RecordingProgress<GenerationProgressDto>();

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    await miRead.System.GenerateCode(new[] { new BuildUnitRef(MiReadCopy.FrontendComponentId, ReactFrontendId) }, progress);
    stopwatch.Stop();

    // Then
    BuildUnitDto frontend = miRead.System.Current.Components
      .Single(component => component.Id == MiReadCopy.FrontendComponentId)
      .BuildUnits.Single(buildUnit => buildUnit.Id == ReactFrontendId);
    Assert.Null(frontend.CodeProblem);
    Assert.Contains(progress.Reports, report => report.MemberName is not null);
    Assert.True(stopwatch.Elapsed <= TypeScriptFrontendTarget, $"Took {stopwatch.ElapsedMilliseconds} ms with {progress.Reports.Count} reports; the target is {TypeScriptFrontendTarget.TotalSeconds} s.");
  }
}
