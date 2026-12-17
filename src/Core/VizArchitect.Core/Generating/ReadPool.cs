using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// One run's reads: at most a set number go at once, and the rest wait for a free slot, starting in
/// the order they were asked for. Reads are kept by language adapter and project path, so a project
/// is read at most once however often it's asked for. Safe to use from several threads.
/// </summary>
public sealed class ReadPool
{
  private readonly ICodeReads reads;
  private readonly SemaphoreSlim slots;
  private readonly CancellationTokenSource cancelling = new CancellationTokenSource();
  private readonly object readsLock = new object();
  private readonly Dictionary<ReadKey, Task<CodeReadResult>> readsByProject = new Dictionary<ReadKey, Task<CodeReadResult>>();

  /// <summary>
  /// Creates the pool for one run.
  /// </summary>
  /// <param name="reads">Does each read.</param>
  /// <param name="buildUnitsAtOnce">How many reads may go at once: 1 or more.</param>
  /// <exception cref="ArgumentOutOfRangeException"><paramref name="buildUnitsAtOnce"/> is less than 1.</exception>
  public ReadPool(ICodeReads reads, int buildUnitsAtOnce)
  {
    ArgumentOutOfRangeException.ThrowIfLessThan(buildUnitsAtOnce, 1);

    this.reads = reads;
    slots = new SemaphoreSlim(buildUnitsAtOnce, buildUnitsAtOnce);
  }

  /// <summary>
  /// The read of this project with this adapter: started now (waiting for a free slot) if it wasn't
  /// asked for before, or the one already asked for.
  /// </summary>
  /// <param name="adapterId">The language adapter to read with.</param>
  /// <param name="fullPath">The full path of the project.</param>
  /// <param name="progress">Told what the read reaches; only the first ask's progress is used.</param>
  public Task<CodeReadResult> ReadOf(ItemId adapterId, string fullPath, IProgress<CodeReadProgress> progress)
  {
    ReadKey key = new ReadKey(adapterId, fullPath);
    lock (readsLock)
    {
      if (readsByProject.TryGetValue(key, out Task<CodeReadResult>? existing))
      {
        return existing;
      }

      // Called here rather than on a new task, so reads queue for a slot in the order they're asked
      // for. It returns at its first wait: reads go on their own task.
      Task<CodeReadResult> read = ReadInSlot(key, progress);
      readsByProject[key] = read;
      return read;
    }
  }

  /// <summary>
  /// Whether this project has been asked for with this adapter, whether or not its read has ended.
  /// </summary>
  public bool HasRead(ItemId adapterId, string fullPath)
  {
    ReadKey key = new ReadKey(adapterId, fullPath);
    lock (readsLock)
    {
      return readsByProject.ContainsKey(key);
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
      all = readsByProject.Values.ToArray();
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

  private async Task<CodeReadResult> ReadInSlot(ReadKey key, IProgress<CodeReadProgress> progress)
  {
    CancellationToken cancel = cancelling.Token;
    await slots.WaitAsync(cancel);
    try
    {
      return await reads.Read(key.AdapterId, key.FullPath, progress, cancel);
    }
    finally
    {
      slots.Release();
    }
  }

  private sealed record ReadKey(ItemId AdapterId, string FullPath);
}
