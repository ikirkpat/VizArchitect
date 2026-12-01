namespace VizArchitect.Core.Editing;

/// <summary>
/// Calls back on a fixed interval, so a holder can keep its edit lock fresh.
/// </summary>
public interface IHeartbeat
{
  /// <summary>
  /// Starts calling <paramref name="beat"/> every <paramref name="interval"/>, on a worker thread.
  /// </summary>
  /// <returns>Disposing it stops the beats.</returns>
  IDisposable Start(TimeSpan interval, Action beat);
}
