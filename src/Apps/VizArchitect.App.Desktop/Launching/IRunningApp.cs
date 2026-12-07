namespace VizArchitect.App.Desktop.Launching;

/// <summary>
/// The one VizArchitect app running for this user: a new launch hands it a plan file to open
/// instead of starting a second app, and the running app hears about it.
/// </summary>
public interface IRunningApp
{
  /// <summary>
  /// Raised in the running app with the full path of a plan file another launch handed over.
  /// </summary>
  event EventHandler<string>? FileHandedOver;

  /// <summary>
  /// Hands a plan file to the app already running, if there is one.
  /// </summary>
  /// <param name="filePath">The full path of the plan file.</param>
  /// <returns>True if a running app took it; false if none answered in time.</returns>
  Task<bool> HandOver(string filePath);

  /// <summary>
  /// Starts taking plan files that later launches hand over, until the app closes.
  /// </summary>
  void Listen();
}
