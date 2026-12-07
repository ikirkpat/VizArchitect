using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The open plan's change list: a tree that follows the map, under the plan's title. It shows only
/// while a plan is open, and can be collapsed to its title.
/// </summary>
public partial class PlanChangesViewModel : ObservableObject
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly Action<PlanChangeDto> jump;
  private readonly PlanChangeExpansion expansion = new PlanChangeExpansion();
  private ItemId? listedPlanId;

  [ObservableProperty]
  private bool isShown;

  [ObservableProperty]
  private string header = string.Empty;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(IsTreeShown))]
  private bool isCollapsed;

  /// <summary>
  /// Creates the change list for an open system.
  /// </summary>
  /// <param name="openSystem">The system whose open plan is listed.</param>
  /// <param name="dialogs">Asks before a revert that drops more than one change.</param>
  /// <param name="jump">Shows an entry's level with its box selected.</param>
  public PlanChangesViewModel(IOpenSystem openSystem, IDialogService dialogs, Action<PlanChangeDto> jump)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.jump = jump;
  }

  /// <summary>
  /// The top entries of the tree: the system's, holding every other.
  /// </summary>
  public ObservableCollection<PlanChangeItemViewModel> Items { get; } = new ObservableCollection<PlanChangeItemViewModel>();

  /// <summary>
  /// Whether the tree shows under the title: not while collapsed.
  /// </summary>
  public bool IsTreeShown => !IsCollapsed;

  /// <summary>
  /// Re-reads the plan's title and change tree: none, and hidden, with no plan open.
  /// </summary>
  public void Reload()
  {
    Items.Clear();
    PlanDto? plan = openSystem.Plans.FirstOrDefault(candidate => candidate.Id == openSystem.OpenPlanId);
    if (plan is null)
    {
      Header = string.Empty;
      IsShown = false;
      listedPlanId = null;
      return;
    }

    if (plan.Id != listedPlanId)
    {
      expansion.Forget();
      listedPlanId = plan.Id;
    }

    Header = plan.Title;
    foreach (PlanChangeDto change in openSystem.PlanChanges)
    {
      Items.Add(new PlanChangeItemViewModel(change, jump, Revert, () => openSystem.CanEdit, expansion));
    }

    IsShown = true;
  }

  private Task Revert(PlanChangeDto change) => PlanReverter.Revert(openSystem, dialogs, change.Item);
}
