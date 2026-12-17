using VizArchitect.App.Cli.Output;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Output;

public class ProgressLogTests
{
  [Fact]
  public void Report_LoadingProject_WritesTheBuildUnitAndLoading()
  {
    // Given
    StringWriter log = new StringWriter();
    ProgressLog progress = new ProgressLog(log);

    // When
    progress.Report(new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.LoadingProject, null, 0, 0));

    // Then
    Assert.Equal("[3/13] MiRead.Core · Loading project…" + Environment.NewLine, log.ToString());
  }

  [Fact]
  public void Report_AStageStart_WritesTheStageWithItsMemberTotal()
  {
    // Given
    StringWriter log = new StringWriter();
    ProgressLog progress = new ProgressLog(log);

    // When
    progress.Report(new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.ReadingMethodFlows, null, 0, 996));

    // Then
    Assert.Equal("[3/13] MiRead.Core · Reading method flows (996)" + Environment.NewLine, log.ToString());
  }

  [Fact]
  public void Report_FindingInheritance_WritesTheStageWithNoTotal()
  {
    // Given
    StringWriter log = new StringWriter();
    ProgressLog progress = new ProgressLog(log);

    // When
    progress.Report(new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.FindingInheritance, null, 0, 0));

    // Then
    Assert.Equal("[3/13] MiRead.Core · Finding inheritance" + Environment.NewLine, log.ToString());
  }

  [Fact]
  public void Report_AMember_WritesTheStageTheMembersCountAndName()
  {
    // Given
    StringWriter log = new StringWriter();
    ProgressLog progress = new ProgressLog(log);

    // When
    progress.Report(new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.ReadingMethodFlows, "Service.Place", 120, 996));

    // Then
    Assert.Equal("[3/13] MiRead.Core · Reading method flows · 120/996 Service.Place" + Environment.NewLine, log.ToString());
  }
}
