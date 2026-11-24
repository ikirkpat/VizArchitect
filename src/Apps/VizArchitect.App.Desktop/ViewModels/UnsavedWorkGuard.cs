using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Editing;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Runs before the user leaves the open system (closing the app, opening another system, or
/// starting a new one). If there's unsaved work, it asks whether to save, discard or stay.
/// </summary>
public sealed class UnsavedWorkGuard
{
  private readonly IDialogService dialogs;
  private readonly Func<Task<bool>> saveOpenSystem;

  /// <summary>
  /// Creates the guard.
  /// </summary>
  /// <param name="dialogs">Asks the user.</param>
  /// <param name="saveOpenSystem">Saves the open system; returns true only if the save finished.</param>
  public UnsavedWorkGuard(IDialogService dialogs, Func<Task<bool>> saveOpenSystem)
  {
    this.dialogs = dialogs;
    this.saveOpenSystem = saveOpenSystem;
  }

  /// <summary>
  /// Whether the user can leave the open system now.
  /// </summary>
  /// <returns>
  /// True with no unsaved work, or after Discard, or after a Save that finished. False after Cancel,
  /// or a Save that failed or that the user backed out of.
  /// </returns>
  public async Task<bool> ConfirmLeave(OpenSystem? openSystem)
  {
    if (openSystem is null || !openSystem.HasUnsavedChanges)
    {
      return true;
    }

    UnsavedChoice choice = await dialogs.AskUnsaved();
    if (choice == UnsavedChoice.Discard)
    {
      return true;
    }

    if (choice == UnsavedChoice.Cancel)
    {
      return false;
    }

    return await saveOpenSystem();
  }
}
