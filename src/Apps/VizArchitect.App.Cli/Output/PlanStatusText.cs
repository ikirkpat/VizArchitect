using VizArchitect.Core.Api;

namespace VizArchitect.App.Cli.Output;

/// <summary>
/// An item's plan statuses as commands print them: a list of lower-case names, such as
/// <c>["renamed", "moved"]</c>, and the problem of a change that no longer lines up.
/// </summary>
public static class PlanStatusText
{
  /// <summary>
  /// The statuses' printed names, or null with no plan, so the field is left out.
  /// </summary>
  public static IReadOnlyList<string>? Of(PlanStatusDto? status)
  {
    if (status is not PlanStatusDto planStatus)
    {
      return null;
    }

    return planStatus.Statuses.Select(OutputMapper.NameOf).ToList();
  }

  /// <summary>
  /// Why the item's change no longer lines up, or null when it does or there's no plan, so the
  /// field is left out.
  /// </summary>
  public static string? ProblemOf(PlanStatusDto? status) => status?.Problem;
}
