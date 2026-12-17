using VizArchitect.CodePort;
using VizArchitect.Core.Api;

namespace VizArchitect.Core.Generating;

/// <summary>
/// Passes a language adapter's reports for one build unit on to the caller of a run, straight
/// away and on the same thread, adding the build unit's name and how far through the run it is.
/// The projects the code references go to the run instead, which may start reading them.
/// </summary>
internal sealed class BuildUnitProgress : IProgress<CodeReadProgress>
{
  private readonly IProgress<GenerationProgressDto> runProgress;
  private readonly string buildUnitName;
  private readonly int buildUnitNumber;
  private readonly Func<int> buildUnitTotal;
  private readonly Action<IReadOnlyList<string>> onProjectsFound;

  /// <summary>
  /// Creates the reporter for one build unit of a run.
  /// </summary>
  /// <param name="runProgress">The caller's progress.</param>
  /// <param name="buildUnitName">The name of the build unit being read.</param>
  /// <param name="buildUnitNumber">Its 1-based number in the run.</param>
  /// <param name="buildUnitTotal">Gives how many build units the run has right now.</param>
  /// <param name="onProjectsFound">Told the projects the code references, when the adapter finds them.</param>
  public BuildUnitProgress(
    IProgress<GenerationProgressDto> runProgress,
    string buildUnitName,
    int buildUnitNumber,
    Func<int> buildUnitTotal,
    Action<IReadOnlyList<string>> onProjectsFound)
  {
    this.runProgress = runProgress;
    this.buildUnitName = buildUnitName;
    this.buildUnitNumber = buildUnitNumber;
    this.buildUnitTotal = buildUnitTotal;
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

    int total = buildUnitTotal();

    GenerationProgressDto report = new GenerationProgressDto(
      buildUnitName,
      buildUnitNumber,
      total,
      value.Stage,
      value.MemberName,
      value.MemberNumber,
      value.MemberTotal);

    runProgress.Report(report);
  }
}
