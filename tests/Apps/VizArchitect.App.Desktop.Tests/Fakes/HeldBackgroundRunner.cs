using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// Holds work and delays until the test finishes them, so a test can look at the app while work
/// is still running.
/// </summary>
public sealed class HeldBackgroundRunner : IBackgroundRunner
{
  private readonly List<Action> heldWork = new List<Action>();
  private readonly List<TaskCompletionSource> delays = new List<TaskCompletionSource>();

  /// <summary>How many pieces of work are held.</summary>
  public int HeldCount => heldWork.Count;

  /// <inheritdoc />
  public Task<T> Run<T>(Func<T> work)
  {
    TaskCompletionSource<T> result = new TaskCompletionSource<T>();
    heldWork.Add(() => Complete(result, work));
    return result.Task;
  }

  /// <inheritdoc />
  public Task Delay(TimeSpan time)
  {
    TaskCompletionSource delay = new TaskCompletionSource();
    delays.Add(delay);
    return delay.Task;
  }

  /// <summary>
  /// Runs every held piece of work, in the order it was started.
  /// </summary>
  public void FinishWork()
  {
    while (heldWork.Count > 0)
    {
      FinishWorkAt(0);
    }
  }

  /// <summary>
  /// Runs one held piece of work: the first started is 0.
  /// </summary>
  public void FinishWorkAt(int index)
  {
    Action work = heldWork[index];
    heldWork.RemoveAt(index);
    work();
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

  private static void Complete<T>(TaskCompletionSource<T> result, Func<T> work)
  {
    try
    {
      result.SetResult(work());
    }
    catch (Exception exception)
    {
      result.SetException(exception);
    }
  }
}
