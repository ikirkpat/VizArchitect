namespace VizArchitect.Core.Editing;

/// <summary>
/// What <see cref="OpenSystem.Changed"/> says about a change: the change just applied, if any.
/// </summary>
public sealed class SystemChangedEventArgs : EventArgs
{
  /// <summary>
  /// Creates the event's details.
  /// </summary>
  /// <param name="change">The change just applied, or null after a save or a code location change.</param>
  public SystemChangedEventArgs(ISystemChange? change)
  {
    Change = change;
  }

  /// <summary>
  /// The change <see cref="OpenSystem.Apply"/> just applied, or null after a save or a code
  /// location change. Screens still re-read everything they show; this is for screen state a plain
  /// reload would lose.
  /// </summary>
  public ISystemChange? Change { get; }
}
