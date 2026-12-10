using System.Collections.Concurrent;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Stands in for the app's UI thread: work posted to it waits in a queue until the test runs it,
/// on the test's thread, with this context current.
/// </summary>
public sealed class QueuedSynchronizationContext : SynchronizationContext
{
  private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> posted = new ConcurrentQueue<(SendOrPostCallback Callback, object? State)>();

  /// <summary>How many pieces of work wait to run.</summary>
  public int WaitingCount => posted.Count;

  /// <inheritdoc />
  public override void Post(SendOrPostCallback callback, object? state) => posted.Enqueue((callback, state));

  /// <summary>
  /// Runs every piece of work posted so far, in order, with this context current.
  /// </summary>
  public void RunPosted()
  {
    SynchronizationContext? before = Current;
    SetSynchronizationContext(this);
    try
    {
      while (posted.TryDequeue(out (SendOrPostCallback Callback, object? State) work))
      {
        work.Callback(work.State);
      }
    }
    finally
    {
      SetSynchronizationContext(before);
    }
  }

  /// <summary>
  /// Creates something with this context current, as the app creates the open system on its UI
  /// thread.
  /// </summary>
  public T Owning<T>(Func<T> create)
  {
    SynchronizationContext? before = Current;
    SetSynchronizationContext(this);
    try
    {
      return create();
    }
    finally
    {
      SetSynchronizationContext(before);
    }
  }
}
