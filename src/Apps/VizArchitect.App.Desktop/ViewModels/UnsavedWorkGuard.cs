using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Runs before the user leaves the open system (closing the app, opening another system, or
/// starting a new one), or switches plans. If there's unsaved work, it asks whether to save,
/// discard or stay.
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
  public async Task<bool> ConfirmLeave(IOpenSystem? openSystem)
  {
    if (openSystem is null || !openSystem.HasUnsavedChanges)
    {
      return true;
    }

    UnsavedChoice choice = await dialogs.AskUnsaved(true);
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

  /// <summary>
  /// Whether the user can open, close or start a plan now. Unsaved work belongs to the plan (or
  /// actual state) it was made in, so it's saved or dropped first. Discard reads the system again
  /// from its folder, so it's offered only for a system that's been saved; it runs in the
  /// background through the map's activity.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="activity">The map's activity, which runs Discard in the background.</param>
  /// <returns>
  /// True with no unsaved work, or after Discard, or after a Save that finished. False after Cancel,
  /// or a Save that failed or that the user backed out of.
  /// </returns>
  /// <exception cref="VizArchitect.Domain.Common.SystemFolderException">Discard couldn't read the folder.</exception>
  /// <exception cref="IOException">Discard couldn't read the folder.</exception>
  public async Task<bool> ConfirmSwitchPlan(IOpenSystem openSystem, MapActivity activity)
  {
    if (!openSystem.HasUnsavedChanges)
    {
      return true;
    }

    bool canDiscard = openSystem.FolderPath is not null;
    UnsavedChoice choice = await dialogs.AskUnsaved(canDiscard);
    if (choice == UnsavedChoice.Discard)
    {
      await activity.WriteInBackground(openSystem.DiscardUnsavedChanges);
      return true;
    }

    if (choice == UnsavedChoice.Cancel)
    {
      return false;
    }

    return await saveOpenSystem();
  }
}
