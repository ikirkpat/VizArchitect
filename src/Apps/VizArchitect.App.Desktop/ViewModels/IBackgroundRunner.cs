namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Runs slow work off the UI thread, and waits, for <see cref="MapActivity"/>. Behind an interface
/// so tests can run work at once, or finish it when they choose.
/// </summary>
public interface IBackgroundRunner
{
  /// <summary>
  /// Runs work off the UI thread and gives its result back.
  /// </summary>
  Task<T> Run<T>(Func<T> work);

  /// <summary>
  /// Ends after the given time.
  /// </summary>
  Task Delay(TimeSpan time);
}
