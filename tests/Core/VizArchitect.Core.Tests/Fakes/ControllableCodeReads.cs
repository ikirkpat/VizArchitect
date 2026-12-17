using VizArchitect.CodePort;
using VizArchitect.Core.Generating;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Reads that wait until the test finishes them, so a test decides when each read ends and in what
/// order. Records the order reads started, how many ran at once at most, and each read's
/// cancellation token. A path given an answer up front with <see cref="AnswerAtOnce"/> finishes as
/// soon as it starts. A read stops when it's cancelled, unless its path is held with
/// <see cref="HoldThroughCancel"/>. Safe for several reads at once.
/// </summary>
public sealed class ControllableCodeReads : ICodeReads
{
  private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(5);

  private readonly object readsLock = new object();
  private readonly Dictionary<string, TaskCompletionSource<CodeReadResult>> pending =
    new Dictionary<string, TaskCompletionSource<CodeReadResult>>();
  private readonly Dictionary<string, CodeReadResult> answersAtOnce = new Dictionary<string, CodeReadResult>();
  private readonly Dictionary<string, IProgress<CodeReadProgress>> progressByPath =
    new Dictionary<string, IProgress<CodeReadProgress>>();
  private readonly Dictionary<string, CancellationToken> tokensByPath = new Dictionary<string, CancellationToken>();
  private readonly List<string> started = new List<string>();
  private readonly HashSet<string> heldThroughCancel = new HashSet<string>();
  private readonly SemaphoreSlim startedSignal = new SemaphoreSlim(0);
  private int running;
  private int mostAtOnce;

  /// <summary>Every path whose read started, in order.</summary>
  public IReadOnlyList<string> Started
  {
    get
    {
      lock (readsLock)
      {
        return started.ToList();
      }
    }
  }

  /// <summary>The most reads that were going at the same time.</summary>
  public int MostAtOnce
  {
    get
    {
      lock (readsLock)
      {
        return mostAtOnce;
      }
    }
  }

  /// <summary>Makes a read of this path finish with this result as soon as it starts.</summary>
  public void AnswerAtOnce(string fullPath, CodeReadResult result)
  {
    lock (readsLock)
    {
      answersAtOnce[fullPath] = result;
    }
  }

  /// <summary>Makes a read of this path keep going when it's cancelled, until the test finishes it.</summary>
  public void HoldThroughCancel(string fullPath)
  {
    lock (readsLock)
    {
      heldThroughCancel.Add(fullPath);
    }
  }

  /// <summary>Finishes the read of this path, which must have started, with this result.</summary>
  public void Finish(string fullPath, CodeReadResult result)
  {
    TaskCompletionSource<CodeReadResult> read = PendingRead(fullPath);
    read.SetResult(result);
  }

  /// <summary>Makes the read of this path, which must have started, throw this error.</summary>
  public void Fail(string fullPath, Exception error)
  {
    TaskCompletionSource<CodeReadResult> read = PendingRead(fullPath);
    read.SetException(error);
  }

  /// <summary>Reports progress on the read of this path, which must have started, as its adapter would.</summary>
  public void Report(string fullPath, CodeReadProgress report)
  {
    IProgress<CodeReadProgress> progress;
    lock (readsLock)
    {
      progress = progressByPath[fullPath];
    }

    progress.Report(report);
  }

  /// <summary>The cancellation token the read of this path, which must have started, was given.</summary>
  public CancellationToken TokenOf(string fullPath)
  {
    lock (readsLock)
    {
      return tokensByPath[fullPath];
    }
  }

  /// <summary>Waits until this many reads have started; fails the test after a few seconds.</summary>
  public async Task WhenStarted(int count)
  {
    while (Started.Count < count)
    {
      bool isSignalled = await startedSignal.WaitAsync(WaitLimit);
      if (!isSignalled)
      {
        throw new TimeoutException($"Only {Started.Count} of {count} reads started.");
      }
    }
  }

  /// <inheritdoc />
  public async Task<CodeReadResult> Read(ItemId adapterId, string fullPath, IProgress<CodeReadProgress> progress, CancellationToken cancel)
  {
    TaskCompletionSource<CodeReadResult> read = Start(fullPath, progress, cancel);
    using CancellationTokenRegistration whenCancelled = cancel.Register(() => StopIfNotHeld(fullPath, read, cancel));
    try
    {
      return await read.Task;
    }
    finally
    {
      lock (readsLock)
      {
        running--;
      }
    }
  }

  private TaskCompletionSource<CodeReadResult> Start(string fullPath, IProgress<CodeReadProgress> progress, CancellationToken cancel)
  {
    TaskCompletionSource<CodeReadResult> read = new TaskCompletionSource<CodeReadResult>(TaskCreationOptions.RunContinuationsAsynchronously);
    lock (readsLock)
    {
      started.Add(fullPath);
      running++;
      mostAtOnce = Math.Max(mostAtOnce, running);
      pending[fullPath] = read;
      progressByPath[fullPath] = progress;
      tokensByPath[fullPath] = cancel;
      if (answersAtOnce.TryGetValue(fullPath, out CodeReadResult? answer))
      {
        read.SetResult(answer);
      }
    }

    startedSignal.Release();
    return read;
  }

  private void StopIfNotHeld(string fullPath, TaskCompletionSource<CodeReadResult> read, CancellationToken cancel)
  {
    lock (readsLock)
    {
      if (heldThroughCancel.Contains(fullPath))
      {
        return;
      }
    }

    read.TrySetCanceled(cancel);
  }

  private TaskCompletionSource<CodeReadResult> PendingRead(string fullPath)
  {
    lock (readsLock)
    {
      return pending[fullPath];
    }
  }
}
