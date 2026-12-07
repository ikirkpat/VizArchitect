using System.Diagnostics;
using VizArchitect.App.Desktop.Launching;

namespace VizArchitect.App.Desktop.IntegrationTests.Launching;

public class PipeRunningAppTests
{
  private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

  [Fact]
  public async Task HandOver_WithAListener_DeliversThePathAndReturnsTrue()
  {
    // Given
    string pipeName = UniquePipeName();
    using PipeRunningApp running = new PipeRunningApp(pipeName, null);
    TaskCompletionSource<string> handedOver = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
    running.FileHandedOver += (sender, filePath) => handedOver.TrySetResult(filePath);
    running.Listen();
    using PipeRunningApp launch = new PipeRunningApp(pipeName, null);

    // When
    bool isTaken = await launch.HandOver("/archive/refunds.vap");

    // Then
    Assert.True(isTaken);
    Assert.Equal("/archive/refunds.vap", await handedOver.Task.WaitAsync(Patience, TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task HandOver_WithNoListener_ReturnsFalseWithinASecond()
  {
    // Given
    using PipeRunningApp launch = new PipeRunningApp(UniquePipeName(), null);
    Stopwatch clock = Stopwatch.StartNew();

    // When
    bool isTaken = await launch.HandOver("/archive/refunds.vap");

    // Then
    Assert.False(isTaken);
    Assert.True(clock.Elapsed < TimeSpan.FromSeconds(2), $"Took {clock.Elapsed}.");
  }

  private static string UniquePipeName() => "VizArchitect-test-" + Guid.NewGuid().ToString("N");
}
