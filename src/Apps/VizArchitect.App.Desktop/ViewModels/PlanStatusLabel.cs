using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Names an item's plan statuses for the user, such as "Renamed, Moved".
/// </summary>
public static class PlanStatusLabel
{
  /// <summary>
  /// The statuses' names, or null with no plan open or when the plan doesn't change the item.
  /// </summary>
  public static string? Of(PlanStatusDto? status)
  {
    if (status is not PlanStatusDto planStatus)
    {
      return null;
    }

    List<string> names = planStatus.Statuses
      .Where(candidate => candidate != PlanStatus.Unchanged)
      .Select(NameOf)
      .ToList();

    if (names.Count == 0)
    {
      return null;
    }

    return string.Join(MapText.PlanStatusSeparator, names);
  }

  private static string NameOf(PlanStatus status)
  {
    switch (status)
    {
      case PlanStatus.New:
        return MapText.PlanNew;
      case PlanStatus.Removed:
        return MapText.PlanRemoved;
      case PlanStatus.Renamed:
        return MapText.PlanRenamed;
      case PlanStatus.Moved:
        return MapText.PlanMoved;
      default:
        return MapText.PlanModified;
    }
  }
}
