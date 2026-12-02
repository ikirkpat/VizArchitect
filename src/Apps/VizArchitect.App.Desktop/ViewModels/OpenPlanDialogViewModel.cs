using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Plan → Open Plan: lists every plan by title and gives back the one the user picks.
/// </summary>
public partial class OpenPlanDialogViewModel : ObservableObject
{
  [ObservableProperty]
  private PlanDto? selected;

  /// <summary>
  /// Creates the dialog for the system's plans.
  /// </summary>
  public OpenPlanDialogViewModel(IReadOnlyList<PlanDto> plans)
  {
    Plans = plans;
  }

  /// <summary>
  /// Every plan, in the order the system keeps them.
  /// </summary>
  public IReadOnlyList<PlanDto> Plans { get; }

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

    Picked = Selected;
    return true;
  }
}
