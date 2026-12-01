namespace VizArchitect.Core.Editing;

/// <summary>
/// A heartbeat on a <see cref="PeriodicTimer"/>.
/// </summary>
public sealed class PeriodicHeartbeat : IHeartbeat
{
  /// <inheritdoc />
  public IDisposable Start(TimeSpan interval, Action beat)
  {
    PeriodicTimer timer = new PeriodicTimer(interval);
    _ = Beat(timer, beat);
    return timer;
  }

  // Ends when the timer is disposed: WaitForNextTickAsync then returns false.
  private static async Task Beat(PeriodicTimer timer, Action beat)
  {
    while (await timer.WaitForNextTickAsync())
    {
      beat();
    }
  }
}
