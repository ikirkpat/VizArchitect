namespace VizArchitect.Core.Editing;

/// <summary>
/// Lets one write to the open system run at a time, from any thread: a write that arrives while
/// another runs waits for it to finish. An async write holds the gate across its awaits. A write
/// mustn't start another one inside it; it would wait for itself.
/// </summary>
public sealed class WriteGate
{
  private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);

  /// <summary>
  /// Runs a write once no other write runs.
  /// </summary>
  public void Run(Action write)
  {
    gate.Wait();
    try
    {
      write();
    }
    finally
    {
      gate.Release();
    }
  }

  /// <summary>
  /// Runs a write that gives a result once no other write runs.
  /// </summary>
  public T Run<T>(Func<T> write)
  {
    gate.Wait();
    try
    {
      return write();
    }
    finally
    {
      gate.Release();
    }
  }

  /// <summary>
  /// Runs an async write once no other write runs, holding the gate until it ends.
  /// </summary>
  public async Task RunAsync(Func<Task> write)
  {
    await gate.WaitAsync().ConfigureAwait(false);
    try
    {
      await write().ConfigureAwait(false);
    }
    finally
    {
      gate.Release();
    }
  }

  /// <summary>
  /// Runs an async write that gives a result once no other write runs, holding the gate until it
  /// ends.
  /// </summary>
  public async Task<T> RunAsync<T>(Func<Task<T>> write)
  {
    await gate.WaitAsync().ConfigureAwait(false);
    try
    {
      return await write().ConfigureAwait(false);
    }
    finally
    {
      gate.Release();
    }
  }
}
