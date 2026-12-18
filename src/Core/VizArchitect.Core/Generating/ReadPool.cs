using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// One run's reads: at most a set number go at once, and the rest wait for a free slot, starting in
/// the order they were asked for. Each ask starts its own read: the caller asks once per project.
/// Safe to use from several threads.
/// </summary>
public sealed class ReadPool
{
  private readonly ICodeReads reads;
  private readonly SemaphoreSlim slots;
  private readonly CancellationTokenSource cancelling = new CancellationTokenSource();
  private readonly object readsLock = new object();
  private readonly List<Task<CodeReadResult>> started = new List<Task<CodeReadResult>>();

  /// <summary>
  /// Creates the pool for one run.
  /// </summary>
  /// <param name="reads">Does each read.</param>
  /// <param name="buildUnitsAtOnce">How many reads may go at once: 1 or more.</param>
  /// <exception cref="ArgumentOutOfRangeException"><paramref name="buildUnitsAtOnce"/> is less than 1.</exception>
  public ReadPool(ICodeReads reads, int buildUnitsAtOnce)
  {
    ArgumentOutOfRangeException.ThrowIfLessThan(buildUnitsAtOnce, GenerationLimit.Minimum);

    this.reads = reads;
    slots = new SemaphoreSlim(buildUnitsAtOnce, buildUnitsAtOnce);
  }

  /// <summary>
  /// A read of this project with this adapter, started now, waiting for a free slot.
  /// </summary>
  /// <param name="adapterId">The language adapter to read with.</param>
  /// <param name="fullPath">The full path of the project.</param>
  /// <param name="progress">Told what the read reaches.</param>
  public Task<CodeReadResult> ReadOf(ItemId adapterId, string fullPath, IProgress<CodeReadProgress> progress)
  {
    lock (readsLock)
    {
      // Called here rather than on a new task, so reads queue for a slot in the order they're asked
      // for. It returns at its first wait: reads go on their own task.
      Task<CodeReadResult> read = ReadInSlot(adapterId, fullPath, progress);
      started.Add(read);
      return read;
    }
  }

  /// <summary>
  /// Cancels every read still waiting or going; no read starts after this.
  /// </summary>
  public void CancelAll()
  {
    cancelling.Cancel();
  }

  /// <summary>
  /// Ends once every read asked for so far has ended, however it ended.
  /// </summary>
  public async Task WhenIdle()
  {
    Task<CodeReadResult>[] all;
    lock (readsLock)
    {
      all = started.ToArray();
    }

    foreach (Task<CodeReadResult> read in all)
    {
      // Only that the read has ended matters here, not how: a cancelled or failed read has ended too.
      try
      {
        await read.ConfigureAwait(false);
      }
      catch (Exception)
      {
      }
    }
  }

  private async Task<CodeReadResult> ReadInSlot(ItemId adapterId, string fullPath, IProgress<CodeReadProgress> progress)
  {
    CancellationToken cancel = cancelling.Token;
    await slots.WaitAsync(cancel);
    try
    {
      return await reads.Read(adapterId, fullPath, progress, cancel);
    }
    finally
    {
      slots.Release();
    }
  }
}
