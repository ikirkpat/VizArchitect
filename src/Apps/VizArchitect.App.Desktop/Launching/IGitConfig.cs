namespace VizArchitect.App.Desktop.Launching;

/// <summary>
/// Reads git's settings on this machine.
/// </summary>
public interface IGitConfig
{
  /// <summary>
  /// The <c>user.email</c> git uses in a folder, or in the person's general git settings.
  /// </summary>
  /// <param name="folder">A folder in a git repository; null for the general settings alone.</param>
  /// <returns>The email, or null when none is set or git couldn't be asked.</returns>
  string? UserEmail(string? folder);
}
