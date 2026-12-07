using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Plan → Open Plan: lists the plans in the plans folder, then this machine's recent plan files
/// with their path, and gives back the one the user picks, or a plan file picked with Browse….
/// </summary>
public partial class OpenPlanDialogViewModel : ObservableObject
{
  private readonly IDialogService dialogs;
  private readonly string? startFolder;

  [ObservableProperty]
  private OpenPlanChoice? selected;

  [ObservableProperty]
  private string? pickedFile;

  /// <summary>
  /// Creates the dialog for the system's plans. <see cref="PickedFile"/> is the plan file picked
  /// with Browse…, or null if none was.
  /// </summary>
  /// <param name="plans">The system's plans, as Core lists them.</param>
  /// <param name="dialogs">Asks for a plan file on Browse….</param>
  /// <param name="startFolder">The folder Browse… starts in, or null.</param>
  public OpenPlanDialogViewModel(IReadOnlyList<PlanDto> plans, IDialogService dialogs, string? startFolder)
  {
    this.dialogs = dialogs;
    this.startFolder = startFolder;
    Plans = plans.Select(plan => new OpenPlanChoice(plan)).ToList();
  }

  /// <summary>
  /// Every plan, in the order the system keeps them.
  /// </summary>
  public IReadOnlyList<OpenPlanChoice> Plans { get; }

  /// <summary>
  /// The plan picked on OK, or null until then.
  /// </summary>
  public PlanDto? Picked { get; private set; }

  /// <summary>
  /// Handles OK: picks the selected plan.
  /// </summary>
  /// <returns>Whether the dialog can close: false while no plan is selected.</returns>
  public bool Confirm()
  {
    if (Selected is null)
    {
      return false;
    }

    Picked = Selected.Plan;
    return true;
  }

  // Picks a plan file anywhere; the dialog closes once one is picked.
  [RelayCommand]
  private async Task Browse()
  {
    PickedFile = await dialogs.PickPlanFileToOpen(startFolder);
  }
}
