using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// Passes a language adapter's reports for one build unit's read on to the caller of a run,
/// straight away and on the same thread, adding the build unit's name, the read's number and the
/// run's counts. Reports go out one at a time, under the run's report lock, whichever read made
/// them. The projects the code references go to the run instead, which may start reading them.
/// </summary>
internal sealed class BuildUnitProgress : IProgress<CodeReadProgress>
{
  private readonly IProgress<GenerationProgressDto> runProgress;
  private readonly string buildUnitName;
  private readonly int buildUnitNumber;
  private readonly RunCounts counts;
  private readonly Action<IReadOnlyList<string>> onProjectsFound;

  /// <summary>
  /// Creates the reporter for one build unit of a run.
  /// </summary>
  /// <param name="runProgress">The caller's progress.</param>
  /// <param name="buildUnitName">The name of the build unit being read.</param>
  /// <param name="buildUnitNumber">The read's 1-based number in the run.</param>
  /// <param name="counts">The run's counts and report lock.</param>
  /// <param name="onProjectsFound">Told the projects the code references, when the adapter finds them.</param>
  public BuildUnitProgress(
    IProgress<GenerationProgressDto> runProgress,
    string buildUnitName,
    int buildUnitNumber,
    RunCounts counts,
    Action<IReadOnlyList<string>> onProjectsFound)
  {
    this.runProgress = runProgress;
    this.buildUnitName = buildUnitName;
    this.buildUnitNumber = buildUnitNumber;
    this.counts = counts;
    this.onProjectsFound = onProjectsFound;
  }

  /// <inheritdoc />
  public void Report(CodeReadProgress value)
  {
    if (value.ProjectPaths is not null)
    {
      onProjectsFound(value.ProjectPaths);
      return;
    }

    ReportToRun(value.Stage, value.MemberName, value.MemberNumber, value.MemberTotal);
  }

  /// <summary>
  /// Reports that this read has ended, however it ended.
  /// </summary>
  public void Finished()
  {
    ReportToRun(GenerationStage.Finished, null, 0, 0);
  }

  private void ReportToRun(GenerationStage stage, string? memberName, int memberNumber, int memberTotal)
  {
    lock (counts.ReportLock)
    {
      GenerationProgressDto report = new GenerationProgressDto(
        buildUnitName,
        buildUnitNumber,
        counts.Done,
        counts.Total,
        stage,
        memberName,
        memberNumber,
        memberTotal);

      runProgress.Report(report);
    }
  }
}
