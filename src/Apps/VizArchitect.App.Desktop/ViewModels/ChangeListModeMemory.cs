using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The change list view mode last picked on this machine, one per app. A new window's change list
/// starts with it. It's Minimal until one is picked, or when the saved one can't be read. A settings
/// file that can't be read or written is shown as an error; the mode in memory stays as it is.
/// </summary>
public sealed class ChangeListModeMemory
{
  private readonly IMachineSettings machineSettings;
  private readonly IDialogService dialogs;
  private readonly IBackgroundRunner backgroundRunner;

  /// <summary>
  /// Creates the memory, at Minimal until <see cref="Load"/> reads the saved mode.
  /// </summary>
  /// <param name="machineSettings">Where the last picked mode is kept.</param>
  /// <param name="dialogs">Shows a settings file that can't be read or written.</param>
  /// <param name="backgroundRunner">Writes each pick off the UI thread.</param>
  public ChangeListModeMemory(IMachineSettings machineSettings, IDialogService dialogs, IBackgroundRunner backgroundRunner)
  {
    this.machineSettings = machineSettings;
    this.dialogs = dialogs;
    this.backgroundRunner = backgroundRunner;
  }

  /// <summary>The mode last picked: the one a new window's change list starts with.</summary>
  public ChangeListViewMode Last { get; private set; } = ChangeListViewMode.Minimal;

  /// <summary>
  /// Reads the mode last picked on this machine, if one was.
  /// </summary>
  public async Task Load()
  {
    try
    {
      ChangeListViewMode? saved = await machineSettings.ChangeListViewMode();
      if (saved is not ChangeListViewMode mode)
      {
        return;
      }

      Last = mode;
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

  /// <summary>
  /// Keeps a mode the user just picked, and writes it to this machine's settings in the background.
  /// </summary>
  /// <param name="mode">The mode picked.</param>
  public async Task Note(ChangeListViewMode mode)
  {
    Last = mode;

    try
    {
      Task write = await backgroundRunner.Run(() => machineSettings.SetChangeListViewMode(mode));
      await write;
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
