using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapActivityTests
{
  [Fact]
  public void Run_WhileWorking_IsBusy()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);

    // When
    _ = activity.RunInBackground(() => 1);

    // Then
    Assert.True(activity.IsBusy);
  }

  [Fact]
  public void ShowBarBeforeHeavyWork_WhileBusy_ShowsTheBarAtOnce()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);

    // When
    _ = activity.Run(() => activity.ShowBarBeforeHeavyWork());

    // Then
    Assert.True(activity.IsBarShown);
  }

  [Fact]
  public void ShowBarBeforeHeavyWork_WaitsAFrame_SoTheBarIsDrawnFirst()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);
    Task shown = Task.CompletedTask;
    _ = activity.Run(() => shown = activity.ShowBarBeforeHeavyWork());
    bool wasDoneBeforeTheFrame = shown.IsCompleted;

    // When
    runner.EndDelays();

    // Then
    Assert.False(wasDoneBeforeTheFrame);
    Assert.True(shown.IsCompleted);
  }

  [Fact]
  public async Task ShowBarBeforeHeavyWork_NotBusy_ShowsNoBar()
  {
    // Given
    MapActivity activity = new MapActivity(new InlineBackgroundRunner());

    // When
    await activity.ShowBarBeforeHeavyWork();

    // Then
    Assert.False(activity.IsBarShown);
  }

  [Fact]
  public void Run_BeforeTheDelayEnds_HidesTheBar()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);

    // When
    _ = activity.RunInBackground(() => 1);

    // Then
    Assert.False(activity.IsBarShown);
  }

  [Fact]
  public void Run_AfterTheDelayEnds_ShowsTheBar()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);
    _ = activity.RunInBackground(() => 1);

    // When
    runner.EndDelays();

    // Then
    Assert.True(activity.IsBarShown);
  }

  [Fact]
  public async Task Run_WhenDone_IsNotBusyAndHidesTheBar()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);
    Task<int> run = activity.RunInBackground(() => 1);
    runner.EndDelays();

    // When
    runner.FinishWork();
    await run;

    // Then
    Assert.False(activity.IsBusy);
    Assert.False(activity.IsBarShown);
  }

  [Fact]
  public async Task Run_TwoAtOnce_StaysBusyUntilBothEnd()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);
    Task<int> first = activity.RunInBackground(() => 1);
    Task<int> second = activity.RunInBackground(() => 2);

    // When
    runner.FinishWorkAt(0);
    await first;
    bool isBusyWithOneLeft = activity.IsBusy;
    runner.FinishWork();
    await second;

    // Then
    Assert.True(isBusyWithOneLeft);
    Assert.False(activity.IsBusy);
  }

  [Fact]
  public async Task Run_DelayEndingAfterTheWork_LeavesTheBarHidden()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    MapActivity activity = new MapActivity(runner);
    Task<int> run = activity.RunInBackground(() => 1);
    runner.FinishWork();
    await run;

    // When
    runner.EndDelays();

    // Then
    Assert.False(activity.IsBarShown);
  }

  [Fact]
  public async Task RunInBackground_GivesTheWorksResult()
  {
    // Given
    MapActivity activity = new MapActivity(new InlineBackgroundRunner());

    // When
    int result = await activity.RunInBackground(() => 42);

    // Then
    Assert.Equal(42, result);
  }
}
