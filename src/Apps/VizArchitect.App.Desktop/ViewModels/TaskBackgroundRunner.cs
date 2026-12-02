namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Runs work on the thread pool and waits with a timer.
/// </summary>
public sealed class TaskBackgroundRunner : IBackgroundRunner
{
  /// <inheritdoc />
  public Task<T> Run<T>(Func<T> work) => Task.Run(work);

  /// <inheritdoc />
  public Task Delay(TimeSpan time) => Task.Delay(time);
}
