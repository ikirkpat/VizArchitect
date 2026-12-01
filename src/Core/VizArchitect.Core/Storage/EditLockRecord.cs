namespace VizArchitect.Core.Storage;

/// <summary>
/// The edit lock record kept in a system folder: which app may change the system, and since
/// when. A record is stale once its holder has done nothing for longer than its limit, and the
/// next app to take the lock replaces it.
/// </summary>
/// <param name="Holder">Which app holds it: <see cref="DesktopHolder"/>, <see cref="SessionHolder"/> or <see cref="CommandHolder"/>.</param>
/// <param name="HolderId">The holder's own ID: the desktop's, a session's token, or one command's.</param>
/// <param name="Machine">The machine it was taken on.</param>
/// <param name="Since">When it was taken.</param>
/// <param name="LastActivity">When its holder last showed it was still working.</param>
public sealed record EditLockRecord(
  string Holder,
  string HolderId,
  string Machine,
  DateTimeOffset Since,
  DateTimeOffset LastActivity)
{
  /// <summary>The desktop app, from its first unsaved change until it saves or discards.</summary>
  public const string DesktopHolder = "desktop";

  /// <summary>An agent's command-line session, from <c>lock</c> to <c>unlock</c>.</summary>
  public const string SessionHolder = "cli-session";

  /// <summary>One command-line change, run outside a session, while it runs.</summary>
  public const string CommandHolder = "cli-command";

  /// <summary>How long the desktop or a one-off command may go without activity before its lock is stale.</summary>
  public const int StaleAfterMinutes = 2;

  /// <summary>How long a session may go without a command before its lock is stale.</summary>
  public const int SessionStaleAfterMinutes = 10;

  /// <summary>Whether the holder is an agent's command-line session.</summary>
  public bool IsSession => Holder == SessionHolder;

  /// <summary>
  /// Whether the holder has done nothing for longer than its limit, as of <paramref name="now"/>.
  /// </summary>
  public bool IsStale(DateTimeOffset now)
  {
    int limitMinutes = StaleAfterMinutes;
    if (IsSession)
    {
      limitMinutes = SessionStaleAfterMinutes;
    }

    TimeSpan idle = now - LastActivity;
    return idle > TimeSpan.FromMinutes(limitMinutes);
  }
}
