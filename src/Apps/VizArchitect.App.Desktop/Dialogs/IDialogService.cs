using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Dialogs;

/// <summary>
/// Everything that asks the user something in a separate window: file and folder pickers, message boxes
/// and the app's own dialogs. View models use it so they can be tested without real windows.
/// </summary>
public interface IDialogService
{
  /// <summary>
  /// Asks where a new system folder goes. Returns null if the user backs out.
  /// </summary>
  Task<string?> PickFolderToSave();

  /// <summary>
  /// Asks which system file to open, showing <c>.vas</c> files. Returns null if the user backs out.
  /// </summary>
  Task<string?> PickSystemFileToOpen();

  /// <summary>
  /// Asks which file File → Open… opens, showing <c>.vas</c> system files and <c>.vap</c> plan
  /// files. Returns null if the user backs out.
  /// </summary>
  Task<string?> PickSystemOrPlanFileToOpen();

  /// <summary>
  /// Asks where to save a plan file, showing <c>.vap</c> files, suggesting
  /// <paramref name="suggestedName"/> and starting in <paramref name="startFolder"/> if given.
  /// Returns null if the user backs out.
  /// </summary>
  Task<string?> PickPlanFileToSave(string suggestedName, string? startFolder);

  /// <summary>
  /// Asks for a plan file to open, showing <c>.vap</c> files and starting in
  /// <paramref name="startFolder"/> if given. Returns null if the user backs out.
  /// </summary>
  Task<string?> PickPlanFileToOpen(string? startFolder);

  /// <summary>
  /// Asks where the system's code is. Returns null if the user backs out.
  /// </summary>
  Task<string?> PickCodeFolder();

  /// <summary>
  /// Asks which file a build unit's code is in, starting in <paramref name="startFolder"/> if
  /// given. Returns null if the user backs out.
  /// </summary>
  Task<string?> PickBuildUnitFile(string? startFolder);

  /// <summary>
  /// Asks which folder a build unit's code is in, starting in <paramref name="startFolder"/> if
  /// given. Returns null if the user backs out.
  /// </summary>
  Task<string?> PickBuildUnitFolder(string? startFolder);

  /// <summary>
  /// Asks which folder on this machine the system's code artifacts go in, starting in
  /// <paramref name="startFolder"/> if given. Returns null if the user backs out.
  /// </summary>
  Task<string?> PickCodeArtifactsFolder(string? startFolder);

  /// <summary>
  /// Asks whether to save, discard or keep unsaved work.
  /// </summary>
  /// <param name="canDiscard">Whether to offer Discard; a system never saved has nothing to go back to.</param>
  Task<UnsavedChoice> AskUnsaved(bool canDiscard);

  /// <summary>
  /// Asks what happens to the code artifacts in the place a save is moving them from: Move,
  /// Delete or Leave. Returns null if the user cancels the save.
  /// </summary>
  Task<CodeArtifactsCarryOver?> AskCodeArtifactsCarryOver(CodeArtifactsCarryOverQuestion question);

  /// <summary>
  /// Asks the user to confirm something. Returns true if they chose <paramref name="confirmText"/>,
  /// false if they cancelled.
  /// </summary>
  Task<bool> Confirm(string title, string question, string confirmText);

  /// <summary>
  /// Tells the user something went wrong.
  /// </summary>
  Task ShowError(string message);

  /// <summary>
  /// Tells the user something that isn't an error, in a message window with this title.
  /// </summary>
  Task ShowInfo(string title, string message);

  /// <summary>
  /// Asks for a comment's Markdown text. Returns it, never blank, or null if the user backs out.
  /// </summary>
  Task<string?> AskComment();

  /// <summary>
  /// Shows the dialog for a dialog view model. Returns true if the user confirmed it.
  /// </summary>
  Task<bool> ShowDialog(object dialogViewModel);
}
