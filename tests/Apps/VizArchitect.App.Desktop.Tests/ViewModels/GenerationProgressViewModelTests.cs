using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class GenerationProgressViewModelTests
{
  [Fact]
  public void Report_AMember_ShowsTheBuildUnitTheStageAndTheMember()
  {
    // Given
    GenerationProgressViewModel progress = new GenerationProgressViewModel(null);
    GenerationProgressDto report = new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.ReadingMethodFlows, "Service.Place", 120, 996);

    // When
    progress.Report(report);

    // Then
    BuildUnitProgressLineViewModel line = Assert.Single(progress.Lines);
    Assert.Equal("MiRead.Core", line.BuildUnitText);
    Assert.Equal("Reading method flows · member 120 of 996", line.StageText);
    Assert.Equal("Service.Place", line.MemberText);
    Assert.True(line.HasMember);
  }

  [Fact]
  public void Report_LoadingProject_ShowsLoadingWithNoMember()
  {
    // Given
    GenerationProgressViewModel progress = new GenerationProgressViewModel(null);
    GenerationProgressDto report = new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.LoadingProject, null, 0, 0);

    // When
    progress.Report(report);

    // Then
    BuildUnitProgressLineViewModel line = Assert.Single(progress.Lines);
    Assert.Equal("Loading project…", line.StageText);
    Assert.Equal("", line.MemberText);
    Assert.False(line.HasMember);
  }

  [Fact]
  public void Report_AStageStart_ShowsTheStageWithNoMember()
  {
    // Given
    GenerationProgressViewModel progress = new GenerationProgressViewModel(null);
    progress.Report(new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.ReadingMembers, "Service.Place", 996, 996));
    GenerationProgressDto report = new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.FindingCalls, null, 0, 996);

    // When
    progress.Report(report);

    // Then
    BuildUnitProgressLineViewModel line = Assert.Single(progress.Lines);
    Assert.Equal("Finding calls", line.StageText);
    Assert.False(line.HasMember);
  }

  [Fact]
  public void Report_TwoBuildUnits_ShowsALineForEach()
  {
    // Given
    GenerationProgressViewModel progress = new GenerationProgressViewModel(null);

    // When
    progress.Report(new GenerationProgressDto("MiRead.Core", 1, 0, 2, GenerationStage.ReadingMembers, "Service.Place", 1, 9));
    progress.Report(new GenerationProgressDto("MiRead.Api", 2, 0, 2, GenerationStage.LoadingProject, null, 0, 0));
    progress.Report(new GenerationProgressDto("MiRead.Core", 1, 0, 2, GenerationStage.ReadingMembers, "Service.Pay", 2, 9));

    // Then
    Assert.Equal(new[] { "MiRead.Core", "MiRead.Api" }, progress.Lines.Select(line => line.BuildUnitText));
    Assert.Equal("Service.Pay", progress.Lines[0].MemberText);
    Assert.Equal("Loading project…", progress.Lines[1].StageText);
  }

  [Fact]
  public void Report_Finished_RemovesThatBuildUnitsLine()
  {
    // Given
    GenerationProgressViewModel progress = new GenerationProgressViewModel(null);
    progress.Report(new GenerationProgressDto("MiRead.Core", 1, 0, 2, GenerationStage.ReadingMembers, "Service.Place", 1, 9));
    progress.Report(new GenerationProgressDto("MiRead.Api", 2, 0, 2, GenerationStage.LoadingProject, null, 0, 0));

    // When
    progress.Report(new GenerationProgressDto("MiRead.Core", 1, 1, 2, GenerationStage.Finished, null, 0, 0));

    // Then
    Assert.Equal("MiRead.Api", Assert.Single(progress.Lines).BuildUnitText);
  }

  [Fact]
  public void Report_ShowsXOfYBuildUnitsDone()
  {
    // Given
    GenerationProgressViewModel progress = new GenerationProgressViewModel(null);

    // When
    progress.Report(new GenerationProgressDto("MiRead.Core", 3, 2, 5, GenerationStage.LoadingProject, null, 0, 0));

    // Then
    Assert.Equal("2 of 5 build units done", progress.OverallText);
  }

  [Fact]
  public void Report_ManyReportsBeforeTheUiRuns_PostsOneUpdateAndAppliesThemAll()
  {
    // Given
    QueuedContext ui = new QueuedContext();
    GenerationProgressViewModel progress = new GenerationProgressViewModel(ui);
    progress.Report(new GenerationProgressDto("MiRead.Core", 1, 0, 3, GenerationStage.ReadingMembers, "Service.Place", 1, 996));
    progress.Report(new GenerationProgressDto("MiRead.Api", 2, 0, 3, GenerationStage.LoadingProject, null, 0, 0));
    progress.Report(new GenerationProgressDto("MiRead.Data", 3, 0, 3, GenerationStage.FindingCalls, null, 0, 40));
    progress.Report(new GenerationProgressDto("MiRead.Core", 1, 0, 3, GenerationStage.ReadingMembers, "Service.Pay", 2, 996));

    // When
    int posted = ui.RunAll();

    // Then
    Assert.Equal(1, posted);
    Assert.Equal(new[] { "MiRead.Core", "MiRead.Api", "MiRead.Data" }, progress.Lines.Select(line => line.BuildUnitText));
    Assert.Equal("Service.Pay", progress.Lines[0].MemberText);
  }

  [Fact]
  public void Clear_RemovesEveryLineAndTheOverallText()
  {
    // Given
    GenerationProgressViewModel progress = new GenerationProgressViewModel(null);
    progress.Report(new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.ReadingMembers, "Service.Place", 1, 996));

    // When
    progress.Clear();

    // Then
    Assert.Empty(progress.Lines);
    Assert.Equal("", progress.OverallText);
  }

  // A UI thread that runs what's posted to it only when the test says so.
  private sealed class QueuedContext : SynchronizationContext
  {
    private readonly Queue<(SendOrPostCallback Callback, object? State)> posted =
      new Queue<(SendOrPostCallback Callback, object? State)>();

    public override void Post(SendOrPostCallback d, object? state)
    {
      posted.Enqueue((d, state));
    }

    public int RunAll()
    {
      int count = 0;
      while (posted.Count > 0)
      {
        (SendOrPostCallback callback, object? state) = posted.Dequeue();
        callback(state);
        count++;
      }

      return count;
    }
  }
}
