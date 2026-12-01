namespace VizArchitect.Domain.Common;

/// <summary>
/// A change was refused because another app holds the system's edit lock. It's a
/// <see cref="DomainRuleException"/>, so anything that shows a broken rule shows this too; its
/// message names the app holding the lock and since when.
/// </summary>
public class EditLockedException : DomainRuleException
{
  /// <summary>
  /// Creates the error.
  /// </summary>
  /// <param name="message">What happened, written for the user.</param>
  /// <param name="holder">Which app holds the lock: <c>desktop</c>, <c>cli-session</c> or <c>cli-command</c>.</param>
  /// <param name="since">When it took the lock.</param>
  /// <param name="machine">The machine it took the lock on.</param>
  public EditLockedException(string message, string holder, DateTimeOffset since, string machine)
    : base(message)
  {
    Holder = holder;
    Since = since;
    Machine = machine;
  }

  /// <summary>Which app holds the lock: <c>desktop</c>, <c>cli-session</c> or <c>cli-command</c>.</summary>
  public string Holder { get; }

  /// <summary>When it took the lock.</summary>
  public DateTimeOffset Since { get; }

  /// <summary>The machine it took the lock on.</summary>
  public string Machine { get; }
}
