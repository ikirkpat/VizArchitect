namespace VizArchitect.Core.Api;

/// <summary>
/// Raised after the open system changed: an edit, a save, or a code location change. Screens
/// re-read what they show.
/// </summary>
public sealed class OpenSystemChangedEventArgs : EventArgs
{
  /// <summary>
  /// Creates the event args.
  /// </summary>
  /// <param name="idChange">The item whose ID the change gave a new ID, or null when no ID changed.</param>
  /// <param name="summary">What the change did, or null when it isn't one the user made, such as a reload.</param>
  public OpenSystemChangedEventArgs(ItemIdChange? idChange, ChangeSummaryDto? summary = null)
  {
    IdChange = idChange;
    Summary = summary;
  }

  /// <summary>
  /// The item whose ID the change gave a new ID, or null when no ID changed.
  /// </summary>
  public ItemIdChange? IdChange { get; }

  /// <summary>
  /// What the change did, for a front end to confirm it; null when it isn't a change the user made,
  /// such as a reload, a lock change or opening a plan.
  /// </summary>
  public ChangeSummaryDto? Summary { get; }
}
