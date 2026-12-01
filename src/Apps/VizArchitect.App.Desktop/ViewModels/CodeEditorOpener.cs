using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Open in Editor: opens a box's code in the code editor picked on this machine, or in the
/// computer's default app when none is picked, and then, once per machine, offers to pick one.
/// When Core says why the code can't be opened, that's shown instead. It only reads; it never
/// changes the system, so it works while the system is read only.
/// </summary>
public sealed class CodeEditorOpener
{
  private readonly IMachineSettings machineSettings;
  private readonly ICodeEditorLauncher launcher;
  private readonly CodeEditorPicker picker;
  private readonly IDialogService dialogs;

  /// <summary>
  /// Creates the opener.
  /// </summary>
  /// <param name="machineSettings">Where the picked editor, and whether the hint was shown, are kept.</param>
  /// <param name="launcher">Starts the editor.</param>
  /// <param name="picker">Picks an editor, when the hint is accepted.</param>
  /// <param name="dialogs">Shows problems, errors and the hint.</param>
  public CodeEditorOpener(
    IMachineSettings machineSettings,
    ICodeEditorLauncher launcher,
    CodeEditorPicker picker,
    IDialogService dialogs)
  {
    this.machineSettings = machineSettings;
    this.launcher = launcher;
    this.picker = picker;
    this.dialogs = dialogs;
  }

  /// <summary>
  /// Opens the code at this spot, or shows why it can't be opened.
  /// </summary>
  /// <param name="spot">Where a box's code is, as Core gave it.</param>
  public async Task Open(CodeSpotDto spot)
  {
    if (spot.Problem is not null)
    {
      await dialogs.ShowError(spot.Problem);
      return;
    }

    try
    {
      CodeEditorDto? editor = await machineSettings.CodeEditor();
      await launcher.Open(spot, editor);
      if (editor is null)
      {
        await OfferToPickAnEditor();
      }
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

  // The first time code opens in the default app on this machine, says it opened at the top and
  // offers to pick an editor that goes to the line.
  private async Task OfferToPickAnEditor()
  {
    bool hasShownHint = await machineSettings.HasShownEditorHint();
    if (hasShownHint)
    {
      return;
    }

    await machineSettings.MarkEditorHintShown();
    bool wantsToPick = await dialogs.Confirm(MapText.EditorHintTitle, MapText.EditorHintQuestion, MapText.EditorHintConfirm);
    if (!wantsToPick)
    {
      return;
    }

    await picker.Pick();
  }
}
