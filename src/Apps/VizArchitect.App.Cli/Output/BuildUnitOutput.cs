namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A build unit, as a command prints it.
/// </summary>
/// <param name="ComponentId">The ID of the component holding it.</param>
/// <param name="Id">Its ID, unique within its component.</param>
/// <param name="Name">Its name.</param>
/// <param name="Description">Its description, if any.</param>
/// <param name="CodePath">Where its code is, relative to the code location, if set.</param>
/// <param name="LanguageAdapter">The ID of the language adapter that reads its code, if set.</param>
/// <param name="LastGeneratedAt">When its code was last read, if ever.</param>
/// <param name="CodeProblem">Why its code couldn't be read the last time, if it couldn't.</param>
/// <param name="PlanStatus">Its statuses under the plan the command ran under, in lower case; left out with no plan.</param>
/// <param name="PlanProblem">Why its change in the plan no longer lines up, if it doesn't; left out otherwise.</param>
public sealed record BuildUnitOutput(
  string ComponentId,
  string Id,
  string Name,
  string? Description,
  string? CodePath,
  string? LanguageAdapter,
  DateTimeOffset? LastGeneratedAt,
  string? CodeProblem,
  IReadOnlyList<string>? PlanStatus = null,
  string? PlanProblem = null);
