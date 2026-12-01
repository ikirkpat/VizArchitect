using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Picks the code editor this machine opens code in: shows the Code Editor dialog with the current
/// pick, and saves the new one after OK. Used by Edit → Code Editor… and by the hint Open in Editor
/// shows while no editor is picked.
/// </summary>
public sealed class CodeEditorPicker
{
  private readonly IMachineSettings machineSettings;
  private readonly IDialogService dialogs;

  /// <summary>
  /// Creates the picker.
  /// </summary>
  /// <param name="machineSettings">Where the pick is kept.</param>
  /// <param name="dialogs">How the dialog and any error are shown.</param>
  public CodeEditorPicker(IMachineSettings machineSettings, IDialogService dialogs)
  {
    this.machineSettings = machineSettings;
    this.dialogs = dialogs;
  }

  /// <summary>
  /// Shows the Code Editor dialog and, after OK, saves the editor picked. A settings file that
  /// can't be read or written is shown as an error, and nothing changes.
  /// </summary>
  public async Task Pick()
  {
    try
    {
      CodeEditorDto? current = await machineSettings.CodeEditor();
      CodeEditorDialogViewModel dialog = new CodeEditorDialogViewModel(current);
      bool isPicked = await dialogs.ShowDialog(dialog);
      if (!isPicked || dialog.Picked is null)
      {
        return;
      }

      await machineSettings.SetCodeEditor(dialog.Picked);
    }
    catch (IOException exception)
    {
      await dialogs.ShowError(exception.Message);
    }
    catch (UnauthorizedAccessException exception)
    {
      await dialogs.ShowError(exception.Message);
    }
  }
}
