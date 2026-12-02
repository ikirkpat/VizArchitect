namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A system's details, as <c>system show</c> prints them.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="Name">Its name.</param>
/// <param name="Description">Its description, if any.</param>
/// <param name="CodeGrouping">How its code is grouped: <c>namespace</c> or <c>folder</c>.</param>
/// <param name="LastRefreshedAt">When Refresh All last ran, if ever.</param>
/// <param name="CodeLocation">Where its code is on this machine (the code location in use), if set.</param>
/// <param name="Plans">Its plans, for <c>system show</c>; left out otherwise.</param>
/// <param name="Plan">The plan the command ran under, if any.</param>
/// <param name="PlanStatus">Its statuses under the plan the command ran under, in lower case; left out with no plan.</param>
/// <param name="Changes">The open plan's change tree, for <c>system show</c> under a plan; left out otherwise.</param>
/// <param name="PlanProblem">Why its change in the plan no longer lines up, if it doesn't; left out otherwise.</param>
public sealed record SystemOutput(
  string Id,
  string Name,
  string? Description,
  string CodeGrouping,
  DateTimeOffset? LastRefreshedAt,
  string? CodeLocation,
  IReadOnlyList<PlanSummaryOutput>? Plans = null,
  PlanOutput? Plan = null,
  IReadOnlyList<string>? PlanStatus = null,
  IReadOnlyList<PlanChangeOutput>? Changes = null,
  string? PlanProblem = null);
