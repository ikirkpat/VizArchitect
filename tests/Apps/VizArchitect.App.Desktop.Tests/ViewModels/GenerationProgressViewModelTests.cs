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
    Assert.Equal("MiRead.Core · build unit 3 of 13", progress.BuildUnitText);
    Assert.Equal("Reading method flows · member 120 of 996", progress.StageText);
    Assert.Equal("Service.Place", progress.MemberText);
    Assert.True(progress.HasMember);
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
    Assert.Equal("MiRead.Core · build unit 3 of 13", progress.BuildUnitText);
    Assert.Equal("Loading project…", progress.StageText);
    Assert.Equal("", progress.MemberText);
    Assert.False(progress.HasMember);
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
    Assert.Equal("Finding calls", progress.StageText);
    Assert.False(progress.HasMember);
  }

  [Fact]
  public void Report_TwiceBeforeTheUiThreadRuns_PostsOnceAndShowsTheLatest()
  {
    // Given
    QueuedContext ui = new QueuedContext();
    GenerationProgressViewModel progress = new GenerationProgressViewModel(ui);
    progress.Report(new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.ReadingMembers, "Service.Place", 1, 996));
    progress.Report(new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.ReadingMembers, "Service.Pay", 2, 996));

    // When
    int posted = ui.RunAll();

    // Then
    Assert.Equal(1, posted);
    Assert.Equal("Service.Pay", progress.MemberText);
  }

  [Fact]
  public void Clear_EmptiesEveryLine()
  {
    // Given
    GenerationProgressViewModel progress = new GenerationProgressViewModel(null);
    progress.Report(new GenerationProgressDto("MiRead.Core", 3, 2, 13, GenerationStage.ReadingMembers, "Service.Place", 1, 996));

    // When
    progress.Clear();

    // Then
    Assert.Equal("", progress.BuildUnitText);
    Assert.Equal("", progress.StageText);
    Assert.Equal("", progress.MemberText);
    Assert.False(progress.HasMember);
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
