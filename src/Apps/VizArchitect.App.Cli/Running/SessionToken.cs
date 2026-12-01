namespace VizArchitect.App.Cli.Running;

/// <summary>
/// Finds the session a command runs in: the <c>--session</c> option, or else the
/// <see cref="EnvironmentVariable"/> environment variable.
/// </summary>
public static class SessionToken
{
  /// <summary>The environment variable an agent can set to its session's token.</summary>
  public const string EnvironmentVariable = "VIZARCHITECT_SESSION";

  /// <summary>
  /// The session's token, or null when the command runs outside a session.
  /// </summary>
  /// <param name="option">The <c>--session</c> option's value, if given.</param>
  /// <param name="environment">Reads an environment variable.</param>
  public static string? From(string? option, Func<string, string?> environment)
  {
    if (!string.IsNullOrWhiteSpace(option))
    {
      return option.Trim();
    }

    string? fromEnvironment = environment(EnvironmentVariable);
    if (string.IsNullOrWhiteSpace(fromEnvironment))
    {
      return null;
    }

    return fromEnvironment.Trim();
  }
}
