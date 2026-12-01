namespace VizArchitect.Core.Api;

/// <summary>
/// Which app holds a system's edit lock.
/// </summary>
public enum EditLockHolder
{
  /// <summary>The desktop app, while it has unsaved work.</summary>
  Desktop,

  /// <summary>An agent's command-line session, from <c>lock</c> to <c>unlock</c>.</summary>
  CliSession,

  /// <summary>One command-line change, while it runs.</summary>
  CliCommand,
}
