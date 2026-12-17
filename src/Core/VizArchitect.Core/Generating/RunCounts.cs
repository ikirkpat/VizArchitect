namespace VizArchitect.Core.Generating;

/// <summary>
/// A run's counts for progress: how many build units it has and how many are done. Also the lock
/// every report goes out under, so the caller gets one report at a time from all the reads.
/// </summary>
internal sealed class RunCounts
{
  private readonly object countsLock = new object();
  private int done;
  private int total;

  /// <summary>Held while a report is made and handed to the caller.</summary>
  public object ReportLock { get; } = new object();

  /// <summary>How many of the run's build units are done right now.</summary>
  public int Done
  {
    get
    {
      lock (countsLock)
      {
        return done;
      }
    }
  }

  /// <summary>How many build units the run has right now.</summary>
  public int Total
  {
    get
    {
      lock (countsLock)
      {
        return total;
      }
    }
  }

  /// <summary>A build unit has joined the run, to be read.</summary>
  public void Add()
  {
    lock (countsLock)
    {
      total++;
    }
  }

  /// <summary>A build unit has joined the run already done, since it can't be read.</summary>
  public void AddDone()
  {
    lock (countsLock)
    {
      total++;
      done++;
    }
  }

  /// <summary>A build unit's read has ended.</summary>
  public void Finish()
  {
    lock (countsLock)
    {
      done++;
    }
  }
}
