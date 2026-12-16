namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

/// <summary>
/// Keeps every report it's given, in order, on the thread that reports it, so a test can check what
/// was reported, or ignore it.
/// </summary>
public sealed class RecordingProgress<T> : IProgress<T>
{
  private readonly List<T> reports = new List<T>();
  private readonly object reportsLock = new object();

  /// <summary>Every report so far, in order.</summary>
  public IReadOnlyList<T> Reports
  {
    get
    {
      lock (reportsLock)
      {
        return reports.ToList();
      }
    }
  }

  /// <inheritdoc />
  public void Report(T value)
  {
    lock (reportsLock)
    {
      reports.Add(value);
    }
  }
}
