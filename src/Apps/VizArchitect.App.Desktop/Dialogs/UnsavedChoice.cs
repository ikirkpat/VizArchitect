namespace VizArchitect.App.Desktop.Dialogs;

/// <summary>
/// What the user chose when asked about unsaved work.
/// </summary>
public enum UnsavedChoice
{
  /// <summary>Save the work, then go ahead.</summary>
  Save,

  /// <summary>Drop the work and go ahead.</summary>
  Discard,

  /// <summary>Stay where they are.</summary>
  Cancel,
}
