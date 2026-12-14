using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
  private readonly Action<PlanChangeDto, OpenWay> jump;
  private readonly PlanChangeExpansion expansion = new PlanChangeExpansion();
  private PlanRef? listedPlan;

  [ObservableProperty]
  private bool isShown;

  /// <summary>How wide the change list starts in a window.</summary>
  public const double DefaultWidth = 280;

  /// <summary>
  /// The change list's width in this window, as its right edge was last dragged: screen state,
  /// never saved.
  /// </summary>
  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(ShownWidth))]
  private double width = DefaultWidth;

  /// <summary>
  /// Whether the change list is hidden to a thin strip at the map's edge in this window, while the
  /// plan stays open. Screen state, never saved.
  /// </summary>
  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(ShownWidth))]
  [NotifyPropertyChangedFor(nameof(IsListShown))]
  [NotifyCanExecuteChangedFor(nameof(HideCommand))]
  [NotifyCanExecuteChangedFor(nameof(ShowCommand))]
  private bool isHidden;

  /// <summary>How wide the strip left at the map's edge is while the change list is hidden.</summary>
  public const double HiddenStripWidth = 18;

  /// <summary>
  /// How wide the change list takes up: its width, or the strip's while it's hidden.
  /// </summary>
  public double ShownWidth => IsHidden ? HiddenStripWidth : Width;

  /// <summary>
  /// Whether the change list itself shows, rather than the strip it's hidden to.
  /// </summary>
  public bool IsListShown => !IsHidden;

  // The change list's hide button: hides it to a strip at the map's edge.
  [RelayCommand(CanExecute = nameof(IsListShown))]
  private void Hide() => IsHidden = true;

  // The strip: brings the change list back as it was.
  [RelayCommand(CanExecute = nameof(IsHidden))]
  private void Show() => IsHidden = false;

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
  /// <param name="jump">Shows an entry's level with its box selected, the way given.</param>
  /// <param name="comments">The plan's comments list, shown under the tree.</param>
  public PlanChangesViewModel(IOpenSystem openSystem, IDialogService dialogs, MapActivity activity, Action<PlanChangeDto, OpenWay> jump, PlanCommentsViewModel comments)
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
