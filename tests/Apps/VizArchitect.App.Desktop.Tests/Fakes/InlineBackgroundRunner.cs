using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// Runs work at once, on the calling thread. Delays never end unless the test ends them.
/// </summary>
public sealed class InlineBackgroundRunner : IBackgroundRunner
{
  private readonly List<TaskCompletionSource> delays = new List<TaskCompletionSource>();

  /// <inheritdoc />
  public Task<T> Run<T>(Func<T> work) => Task.FromResult(work());

  /// <inheritdoc />
  public Task Delay(TimeSpan time)
  {
    TaskCompletionSource delay = new TaskCompletionSource();
    delays.Add(delay);
    return delay.Task;
  }

  /// <summary>
  /// Ends every delay started so far.
  /// </summary>
  public void EndDelays()
  {
    List<TaskCompletionSource> started = delays.ToList();
    delays.Clear();
    foreach (TaskCompletionSource delay in started)
    {
      delay.SetResult();
    }
  }
}
