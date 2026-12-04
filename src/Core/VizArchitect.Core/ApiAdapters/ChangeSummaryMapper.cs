using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Planning;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Turns what a change did into the summary front ends show to confirm it.
/// </summary>
public static class ChangeSummaryMapper
{
  /// <summary>
  /// The summary as a DTO, naming the plan the change went into; null when there's no summary.
  /// </summary>
  /// <param name="summary">What the change did, or null.</param>
  /// <param name="openPlan">The plan open when it was made; null with none open.</param>
  public static ChangeSummaryDto? ToDto(ChangeSummary? summary, Plan? openPlan)
  {
    if (summary is null)
    {
      return null;
    }

    return new ChangeSummaryDto(
      summary.Action,
      summary.ItemKind,
      summary.ItemNames,
      summary.Count,
      summary.TargetName,
      openPlan?.Id,
      openPlan?.Title,
      summary.RefusedCount);
  }
}
