namespace VizArchitect.Core.Settings;

/// <summary>
/// This machine's recent plans: plan files outside a system folder's plans folder that were opened,
/// started or saved, kept per system file outside every system folder.
/// </summary>
public interface IRecentPlans
{
  /// <summary>
  /// The recent plan files of the system with this system file, newest first.
  /// </summary>
  /// <param name="systemFilePath">The system file's full path.</param>
  /// <exception cref="IOException">The recent plans file can't be read.</exception>
  Task<IReadOnlyList<string>> For(string systemFilePath);

  /// <summary>
  /// Puts a plan file at the front of a system's recent plans, keeping only the newest.
  /// </summary>
  /// <param name="systemFilePath">The system file's full path.</param>
  /// <param name="planFilePath">The plan file's full path.</param>
  /// <exception cref="IOException">The recent plans file can't be read or written.</exception>
  Task Note(string systemFilePath, string planFilePath);

  /// <summary>
  /// Takes a plan file off a system's recent plans.
  /// </summary>
  /// <param name="systemFilePath">The system file's full path.</param>
  /// <param name="planFilePath">The plan file's full path.</param>
  /// <exception cref="IOException">The recent plans file can't be read or written.</exception>
  Task Forget(string systemFilePath, string planFilePath);
}
