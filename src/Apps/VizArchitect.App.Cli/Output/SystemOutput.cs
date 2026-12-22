namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A system's details, as <c>system show</c> prints them.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="Name">Its name.</param>
/// <param name="Description">Its description, if any.</param>
/// <param name="LastRefreshedAt">When Refresh All last ran, if ever.</param>
/// <param name="CodeLocation">Where its code is on this machine (the code location in use), if set.</param>
/// <param name="CodeArtifacts">Where its code artifacts are saved: <c>machine</c> or <c>systemFiles</c>.</param>
/// <param name="CodeArtifactsFolder">The folder on this machine they're saved in; left out for <c>systemFiles</c>.</param>
/// <param name="PlanStatus">Its statuses under the plan the command ran under, in lower case; left out with no plan.</param>
/// <param name="PlanProblem">Why its change in the plan no longer lines up, if it doesn't; left out otherwise.</param>
public sealed record SystemOutput(
  string Id,
  string Name,
  string? Description,
  DateTimeOffset? LastRefreshedAt,
  string? CodeLocation,
  string CodeArtifacts,
  string? CodeArtifactsFolder,
  IReadOnlyList<string>? PlanStatus = null,
  string? PlanProblem = null);
