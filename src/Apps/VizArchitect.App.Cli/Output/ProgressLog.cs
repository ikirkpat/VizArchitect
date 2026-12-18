using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Output;

/// <summary>
/// Writes code generation's progress as log lines, one per report, such as
/// <c>[3/13] MiRead.Core · Reading method flows · 120/996 Service.Place</c>, where 3 of the run's
/// 13 build units are done. Several build units are read at once, so their lines come mixed, each
/// naming its build unit. Each line is written straight away on the reporting thread, one at a
/// time, so lines stay in the order they came. A read's end writes no line.
/// </summary>
public sealed class ProgressLog : IProgress<GenerationProgressDto>
{
  private static readonly IReadOnlyDictionary<GenerationStage, string> StageNames = new Dictionary<GenerationStage, string>
  {
    [GenerationStage.LoadingProject] = CliText.LoadingProjectStage,
    [GenerationStage.ReadingMembers] = CliText.ReadingMembersStage,
    [GenerationStage.FindingCalls] = CliText.FindingCallsStage,
    [GenerationStage.FindingInheritance] = CliText.FindingInheritanceStage,
    [GenerationStage.ReadingMethodFlows] = CliText.ReadingMethodFlowsStage,
  };

  private readonly TextWriter log;
  private readonly object logLock = new object();

  /// <summary>
  /// Creates a log that writes to <paramref name="log"/>.
  /// </summary>
  public ProgressLog(TextWriter log)
  {
    this.log = log;
  }

  /// <inheritdoc />
  public void Report(GenerationProgressDto value)
  {
    if (value.Stage == GenerationStage.Finished)
    {
      return;
    }

    string line = LineOf(value);
    lock (logLock)
    {
      log.WriteLine(line);
    }
  }

  private static string LineOf(GenerationProgressDto report)
  {
    string stage = StageNames[report.Stage];
    if (report.MemberName is not null)
    {
      return string.Format(
        CliText.ProgressMemberLineFormat,
        report.BuildUnitsDone,
        report.BuildUnitTotal,
        report.BuildUnitName,
        stage,
        report.MemberNumber,
        report.MemberTotal,
        report.MemberName);
    }

    if (report.MemberTotal > 0)
    {
      return string.Format(
        CliText.ProgressStageTotalLineFormat,
        report.BuildUnitsDone,
        report.BuildUnitTotal,
        report.BuildUnitName,
        stage,
        report.MemberTotal);
    }

    return string.Format(
      CliText.ProgressStageLineFormat,
      report.BuildUnitsDone,
      report.BuildUnitTotal,
      report.BuildUnitName,
      stage);
  }
}
