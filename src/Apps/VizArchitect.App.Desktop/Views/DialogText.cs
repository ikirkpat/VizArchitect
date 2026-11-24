namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Text shown in the app's dialogs.
/// </summary>
public static class DialogText
{
  /// <summary>Confirms a dialog.</summary>
  public const string Ok = "OK";

  /// <summary>Closes a dialog without doing anything.</summary>
  public const string Cancel = "Cancel";

  /// <summary>The ID field's label.</summary>
  public const string Id = "ID";

  /// <summary>The name field's label.</summary>
  public const string Name = "Name";

  /// <summary>The description field's label.</summary>
  public const string Description = "Description (optional)";

  /// <summary>The New system dialog's title.</summary>
  public const string NewSystemTitle = "New system";

  /// <summary>The Add component dialog's title.</summary>
  public const string AddComponentTitle = "Add component";

  /// <summary>The Edit component dialog's title.</summary>
  public const string EditComponentTitle = "Edit component";

  /// <summary>The error message box's title.</summary>
  public const string ErrorTitle = "Something went wrong";

  /// <summary>The unsaved work prompt's title.</summary>
  public const string UnsavedTitle = "Unsaved work";

  /// <summary>The unsaved work prompt's question.</summary>
  public const string UnsavedQuestion = "This system has work that hasn't been saved. Save it first?";

  /// <summary>Saves, then goes ahead.</summary>
  public const string Save = "Save";

  /// <summary>Drops the work, then goes ahead.</summary>
  public const string Discard = "Discard";

  /// <summary>The title of the picker for a new system folder.</summary>
  public const string PickFolderToSaveTitle = "Choose an empty folder for the system";

  /// <summary>The title of the picker for a system folder to open.</summary>
  public const string PickFolderToOpenTitle = "Open a system folder";

  /// <summary>The title of the picker for the code's folder.</summary>
  public const string PickCodeFolderTitle = "Choose where the system's code is";
}
