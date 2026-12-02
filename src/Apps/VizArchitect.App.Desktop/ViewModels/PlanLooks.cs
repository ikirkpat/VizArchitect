using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Picks an item's <see cref="PlanLook"/> from its plan statuses.
/// </summary>
public static class PlanLooks
{
  /// <summary>
  /// The look for an item's statuses: new, removed, changed for any other change, or none with
  /// no plan open or no change.
  /// </summary>
  public static PlanLook Of(PlanStatusDto? status)
  {
    if (status is not PlanStatusDto planStatus)
    {
      return PlanLook.None;
    }

    IReadOnlyList<PlanStatus> statuses = planStatus.Statuses;
    if (statuses.Contains(PlanStatus.New))
    {
      return PlanLook.New;
    }

    if (statuses.Contains(PlanStatus.Removed))
    {
      return PlanLook.Removed;
    }

    if (statuses.Any(candidate => candidate != PlanStatus.Unchanged))
    {
      return PlanLook.Changed;
    }

    return PlanLook.None;
  }
}
