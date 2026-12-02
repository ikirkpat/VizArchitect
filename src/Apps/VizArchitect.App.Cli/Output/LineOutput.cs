namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One line on a map level.
/// </summary>
/// <param name="From">The box it starts at.</param>
/// <param name="To">The box it ends at.</param>
/// <param name="Pattern">The name of the pattern it follows, if any.</param>
/// <param name="Count">How many links it stands for.</param>
/// <param name="IsRollUp">Whether it rolls up links with an end inside a closed box.</param>
/// <param name="Breakdown">What its links follow, for a rolled-up line.</param>
/// <param name="Mismatch">Why its far end wasn't found, if it wasn't.</param>
/// <param name="IsMissingReference">Whether code uses a build unit that no saved link references.</param>
/// <param name="PlanStatus">Its statuses under the plan the command ran under, in lower case; left out with no plan.</param>
/// <param name="PlanProblem">Why its change in the plan no longer lines up, if it doesn't; left out otherwise.</param>
public sealed record LineOutput(
  string From,
  string To,
  string? Pattern,
  int Count,
  bool IsRollUp,
  IReadOnlyList<BreakdownOutput> Breakdown,
  MismatchOutput? Mismatch,
  bool IsMissingReference,
  IReadOnlyList<string>? PlanStatus = null,
  string? PlanProblem = null);
