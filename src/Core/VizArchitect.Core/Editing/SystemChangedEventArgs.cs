namespace VizArchitect.Core.Editing;

/// <summary>
/// What <see cref="OpenSystem.Changed"/> says about a change: the change just applied, if any, and
/// what it did.
/// </summary>
public sealed class SystemChangedEventArgs : EventArgs
{
  /// <summary>
  /// Creates the event's details.
  /// </summary>
  /// <param name="change">The change just applied, or null after a save or a code location change.</param>
  /// <param name="summary">What happened, when it isn't the change's own summary (a save); null otherwise.</param>
  public SystemChangedEventArgs(ISystemChange? change, ChangeSummary? summary = null)
  {
    Change = change;
    Summary = summary ?? change?.Summary;
  }

  /// <summary>
  /// The change <see cref="OpenSystem.Apply"/> just applied, or null after a save or a code
  /// location change. Screens still re-read everything they show; this is for screen state a plain
  /// reload would lose.
  /// </summary>
  public ISystemChange? Change { get; }

  /// <summary>
  /// What happened, for a front end to confirm it: the change's summary, or a save's; null for
  /// anything the user didn't just do, such as a reload or opening a plan.
  /// </summary>
  public ChangeSummary? Summary { get; }
}
