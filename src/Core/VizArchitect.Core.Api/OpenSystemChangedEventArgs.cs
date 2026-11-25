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
  public OpenSystemChangedEventArgs(ItemIdChange? idChange)
  {
    IdChange = idChange;
  }

  /// <summary>
  /// The item whose ID the change gave a new ID, or null when no ID changed.
  /// </summary>
  public ItemIdChange? IdChange { get; }
}
