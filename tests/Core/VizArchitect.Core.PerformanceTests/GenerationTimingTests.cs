using System.Diagnostics;
using VizArchitect.CodePort.Net;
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

  private static readonly TimeSpan TestProjectTarget = TimeSpan.FromSeconds(60);

  private static readonly ItemId ReactFrontendId = ItemId.Parse("react-frontend");

  private static readonly ItemId TestsId = ItemId.Parse("miread-tests");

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
  public async Task RefreshAll_OfMiReadFiveAtOnce_IsFasterThanOneAtATime()
  {
    // Given
    await using MiReadCopy forFiveAtOnce = await MiReadCopy.OpenWithSource();
    await using MiReadCopy forOneAtATime = await MiReadCopy.OpenWithSource();

    // When
    TimeSpan fiveAtOnce = await RefreshAllTime(forFiveAtOnce, 5);
    TimeSpan oneAtATime = await RefreshAllTime(forOneAtATime, 1);

    // Then
    string times = $"Five at once took {fiveAtOnce.TotalMilliseconds:F0} ms; one at a time took {oneAtATime.TotalMilliseconds:F0} ms.";
    Assert.True(fiveAtOnce < oneAtATime, times);
    Assert.True(fiveAtOnce <= RefreshAllTarget, $"{times} The target is {RefreshAllTarget.TotalSeconds} s.");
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

  // MiRead.Tests reads close to 100,000 code links, far more than any other build unit.
  [Fact(Explicit = true)]
  public async Task Generate_OfMiReadsTestProject_TakesSixtySecondsAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.OpenWithSource();
    miRead.System.ClosePlan();
    miRead.System.AddBuildUnit(
      MiReadCopy.CoreComponentId,
      TestsId,
      "MiRead.Tests",
      null,
      CodePath.Parse("src/MiRead/Backend/Tests/MiRead.Tests.csproj"),
      CSharpCodeAdapter.AdapterId);
    BuildUnitRef[] requested = { new BuildUnitRef(MiReadCopy.CoreComponentId, TestsId) };
    RecordingProgress<GenerationProgressDto> progress = new RecordingProgress<GenerationProgressDto>();

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    await miRead.System.GenerateCode(requested, progress);
    stopwatch.Stop();

    // Then
    BuildUnitDto tests = miRead.System.Current.Components
      .Single(component => component.Id == MiReadCopy.CoreComponentId)
      .BuildUnits.Single(buildUnit => buildUnit.Id == TestsId);
    Assert.Null(tests.CodeProblem);
    Assert.True(stopwatch.Elapsed <= TestProjectTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {TestProjectTarget.TotalSeconds} s.");
  }

  // How long a Refresh All of this copy takes, reading this many build units at once.
  private static async Task<TimeSpan> RefreshAllTime(MiReadCopy miRead, int buildUnitsAtOnce)
  {
    RecordingProgress<GenerationProgressDto> progress = new RecordingProgress<GenerationProgressDto>();
    Stopwatch stopwatch = Stopwatch.StartNew();
    await miRead.System.RefreshAllCode(progress, buildUnitsAtOnce);
    stopwatch.Stop();
    return stopwatch.Elapsed;
  }
}
