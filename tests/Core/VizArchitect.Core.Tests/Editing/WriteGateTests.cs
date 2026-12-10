using VizArchitect.Core.Editing;

namespace VizArchitect.Core.Tests.Editing;

public class WriteGateTests
{
  private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

  [Fact]
  public async Task Run_AWriteWhileAnotherRuns_WaitsForItToFinish()
  {
    // Given
    WriteGate gate = new WriteGate();
    ManualResetEventSlim firstStarted = new ManualResetEventSlim();
    ManualResetEventSlim letFirstFinish = new ManualResetEventSlim();
    List<string> order = new List<string>();
    Task first = Task.Run(() => gate.Run(() =>
    {
      firstStarted.Set();
      letFirstFinish.Wait(Patience);
      order.Add("first");
    }));
    firstStarted.Wait(Patience);

    // When
    Task second = Task.Run(() => gate.Run(() => order.Add("second")));
    bool isSecondDoneWhileFirstRuns = second.Wait(TimeSpan.FromMilliseconds(100));
    letFirstFinish.Set();
    await Task.WhenAll(first, second);

    // Then
    Assert.False(isSecondDoneWhileFirstRuns);
    Assert.Equal(new[] { "first", "second" }, order);
  }

  [Fact]
  public async Task RunAsync_HoldsTheGateAcrossItsAwaits()
  {
    // Given
    WriteGate gate = new WriteGate();
    TaskCompletionSource letFirstFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    List<string> order = new List<string>();
    Task first = gate.RunAsync(async () =>
    {
      await letFirstFinish.Task;
      order.Add("first");
    });

    // When
    Task second = Task.Run(() => gate.Run(() => order.Add("second")));
    bool isSecondDoneWhileFirstAwaits = second.Wait(TimeSpan.FromMilliseconds(100));
    letFirstFinish.SetResult();
    await Task.WhenAll(first, second);

    // Then
    Assert.False(isSecondDoneWhileFirstAwaits);
    Assert.Equal(new[] { "first", "second" }, order);
  }

  [Fact]
  public void Run_AWriteThatThrows_LetsTheNextOneIn()
  {
    // Given
    WriteGate gate = new WriteGate();

    // When
    Assert.Throws<InvalidOperationException>(() => gate.Run(() => throw new InvalidOperationException()));
    int result = gate.Run(() => 1);

    // Then
    Assert.Equal(1, result);
  }
}
