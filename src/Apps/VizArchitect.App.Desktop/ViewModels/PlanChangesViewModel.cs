using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The open plan's change list: a tree that follows the map, under the plan's title. It shows only
/// while a plan is open, and can be collapsed to its title.
/// </summary>
public partial class PlanChangesViewModel : ObservableObject
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly MapActivity activity;
  private readonly Action<PlanChangeDto> jump;
  private readonly PlanChangeExpansion expansion = new PlanChangeExpansion();
  private PlanRef? listedPlan;

  [ObservableProperty]
  private bool isShown;

  [ObservableProperty]
  private string header = string.Empty;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(IsTreeShown))]
  [NotifyPropertyChangedFor(nameof(CollapseButtonText))]
  private bool isCollapsed;

  /// <summary>
  /// Creates the change list for an open system.
  /// </summary>
  /// <param name="openSystem">The system whose open plan is listed.</param>
  /// <param name="dialogs">Asks before a revert that drops more than one change.</param>
  /// <param name="activity">The map's activity, which runs a revert in the background.</param>
  /// <param name="jump">Shows an entry's level with its box selected.</param>
  /// <param name="comments">The plan's comments list, shown under the tree.</param>
  public PlanChangesViewModel(IOpenSystem openSystem, IDialogService dialogs, MapActivity activity, Action<PlanChangeDto> jump, PlanCommentsViewModel comments)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.activity = activity;
    this.jump = jump;
    Comments = comments;
  }

  /// <summary>
  /// The top entries of the tree: the system's, holding every other.
  /// </summary>
  public ObservableCollection<PlanChangeItemViewModel> Items { get; } = new ObservableCollection<PlanChangeItemViewModel>();

  /// <summary>
  /// The plan's comments list, shown under the tree and collapsed with it.
  /// </summary>
  public PlanCommentsViewModel Comments { get; }

  /// <summary>
  /// Whether the change tree shows under the title: not while collapsed. The comments list
  /// collapses on its own (<see cref="PlanCommentsViewModel.IsCollapsed"/>).
  /// </summary>
  public bool IsTreeShown => !IsCollapsed;

  /// <summary>The collapse toggle's text: what clicking it does, Collapse or Expand.</summary>
  public string CollapseButtonText => IsCollapsed ? MapText.SectionExpand : MapText.SectionCollapse;

  /// <summary>
  /// Re-reads the plan's title and change tree, and starts reading its comments list again: none,
  /// and hidden, with no plan open.
  /// </summary>
  public void Reload()
  {
    Items.Clear();
    _ = Comments.Reload();
    PlanDto? plan = openSystem.Plans.FirstOrDefault(candidate => candidate.Ref == openSystem.OpenPlanRef);
    if (plan is null)
    {
      Header = string.Empty;
      IsShown = false;
      listedPlan = null;
      return;
    }

    if (plan.Ref != listedPlan)
    {
      expansion.Forget();
      listedPlan = plan.Ref;
    }

    Header = plan.Title;
    foreach (PlanChangeDto change in openSystem.PlanChanges)
    {
      Items.Add(new PlanChangeItemViewModel(change, jump, Revert, () => openSystem.CanEdit, expansion));
    }

    IsShown = true;
  }

  private Task Revert(PlanChangeDto change) => PlanReverter.Revert(openSystem, dialogs, activity, change.Item);
}
