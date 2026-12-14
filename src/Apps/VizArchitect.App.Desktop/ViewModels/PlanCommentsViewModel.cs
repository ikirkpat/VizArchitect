using VizArchitect.Domain.Common;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The open plan's comments list: a row per thread the map shows, oldest first. The threads are
/// read from Core in the background (without making the map busy), and a read that finishes after
/// a newer one started is dropped. Empty with no plan open.
/// </summary>
public sealed partial class PlanCommentsViewModel : ObservableObject
{
  private readonly IOpenSystem openSystem;
  private readonly Func<CodeGrouping> grouping;
  private readonly MapActivity activity;
  private readonly Action<ListedThreadDto, OpenWay> show;
  private int readNumber;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(AreRowsShown))]
  [NotifyPropertyChangedFor(nameof(CollapseButtonText))]
  private bool isCollapsed;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(HeadingText))]
  [NotifyPropertyChangedFor(nameof(IsEmpty))]
  private IReadOnlyList<PlanCommentRowViewModel> rows = Array.Empty<PlanCommentRowViewModel>();

  /// <summary>
  /// Creates the comments list for an open system, with no rows read yet.
  /// </summary>
  /// <param name="openSystem">Reads the open plan's threads.</param>
  /// <param name="activity">Runs the read in the background.</param>
  /// <param name="show">Goes to a row's thread on the map, the way given, and opens it.</param>
  /// <param name="grouping">How the window groups build units' code, for the view each thread shows in.</param>
  public PlanCommentsViewModel(IOpenSystem openSystem, MapActivity activity, Action<ListedThreadDto, OpenWay> show, Func<CodeGrouping> grouping)
  {
    this.openSystem = openSystem;
    this.grouping = grouping;
    this.activity = activity;
    this.show = show;
  }

  /// <summary>The list's heading, with how many threads it lists, such as "Comments (3)".</summary>
  public string HeadingText => string.Format(CultureInfo.CurrentCulture, MapText.CommentsHeadingFormat, Rows.Count);

  /// <summary>Whether the plan has no thread to list, so the list says so.</summary>
  public bool IsEmpty => Rows.Count == 0;

  /// <summary>
  /// Whether the rows (or the message saying there are none) show under the heading: not while the
  /// list is collapsed. It collapses on its own, apart from the change list.
  /// </summary>
  public bool AreRowsShown => !IsCollapsed;

  /// <summary>The collapse toggle's text: what clicking it does, Collapse or Expand.</summary>
  public string CollapseButtonText => IsCollapsed ? MapText.SectionExpand : MapText.SectionCollapse;

  /// <summary>
  /// Reads the open plan's threads again in the background, without making the map busy. With no
  /// plan open there are none to read.
  /// </summary>
  public async Task Reload()
  {
    int number = ++readNumber;
    IReadOnlyList<ListedThreadDto> threads = Array.Empty<ListedThreadDto>();
    if (openSystem.OpenPlanId is not null)
    {
      CodeGrouping shownGrouping = grouping();
      threads = await activity.RunAside(() => openSystem.ThreadList(shownGrouping));
    }

    if (number != readNumber)
    {
      return;
    }

    Rows = threads.Select(thread => new PlanCommentRowViewModel(thread, show)).ToList();
  }
}
