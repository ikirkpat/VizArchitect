using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A window's View choices and how each level it kept looks, copied to a new window opened from
/// it. Screen state only, never saved.
/// </summary>
/// <param name="ShowsPlatformLibraries">View → Show Platform Libraries.</param>
/// <param name="ShowsExternalPackages">View → Show External Packages.</param>
/// <param name="ShowsOtherBuildUnits">View → Show Other Build Units.</param>
/// <param name="IsShowingRegions">View → Architectural Shape View.</param>
/// <param name="IsDiffsOnly">View → Diffs → Show Only Diffs.</param>
/// <param name="IsPrimarilyNodes">View → Diffs → Primarily Nodes.</param>
/// <param name="IsShowingRemoved">View → Diffs → Show Removed.</param>
/// <param name="LayoutOrientation">View → Layout.</param>
/// <param name="HiddenLabelPatterns">The integration patterns whose line labels are hidden.</param>
/// <param name="Grouping">View → Group Code by Folder.</param>
/// <param name="Levels">Each kept level's look, by the place it shows.</param>
/// <param name="PlanChangesWidth">The change list's width.</param>
/// <param name="IsPlanChangesCollapsed">Whether the change list's tree is collapsed.</param>
/// <param name="IsPlanChangesHidden">Whether the change list is hidden to a strip.</param>
/// <param name="ChangeListViewMode">How the change list lays out its entries.</param>
public sealed record MapViewState(
  bool ShowsPlatformLibraries,
  bool ShowsExternalPackages,
  bool ShowsOtherBuildUnits,
  bool IsShowingRegions,
  bool IsDiffsOnly,
  bool IsPrimarilyNodes,
  bool IsShowingRemoved,
  LayoutOrientation LayoutOrientation,
  IReadOnlyCollection<string> HiddenLabelPatterns,
  CodeGrouping Grouping,
  IReadOnlyList<(MapPlace Place, LevelViewState State)> Levels,
  double PlanChangesWidth,
  bool IsPlanChangesCollapsed,
  bool IsPlanChangesHidden,
  ChangeListViewMode ChangeListViewMode);
