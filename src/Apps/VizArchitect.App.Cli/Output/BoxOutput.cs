namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One box on a map level.
/// </summary>
/// <param name="Key">The box, written as <c>map show --open</c> and <c>--scope</c> take it.</param>
/// <param name="Kind">What kind of item it is, such as <c>namespace</c> or <c>class</c>.</param>
/// <param name="Name">Its name.</param>
/// <param name="Ownership">Whose it is: <c>viewed</c>, <c>otherOwned</c> or <c>external</c>.</param>
/// <param name="CanOpen">Whether it has contents to open.</param>
/// <param name="IsOpen">Whether it's shown open, with its contents inside it.</param>
/// <param name="Children">The boxes inside it, when it's open.</param>
/// <param name="Code">Where its code is on this machine, or why it can't be opened; null when it has no code to open.</param>
/// <param name="PlanStatus">Its statuses under the plan the command ran under, in lower case; left out with no plan.</param>
/// <param name="PlanProblem">Why its change in the plan no longer lines up, if it doesn't; left out otherwise.</param>
/// <param name="HasLeftOutNeighbors">Whether a box joined to it by a line was left out; only for a <c>--diffs-only</c> read.</param>
/// <param name="Region">For a region's box, how it's drawn; left out otherwise.</param>
public sealed record BoxOutput(
  string Key,
  string Kind,
  string Name,
  string Ownership,
  bool CanOpen,
  bool IsOpen,
  IReadOnlyList<BoxOutput> Children,
  CodeOutput? Code,
  IReadOnlyList<string>? PlanStatus = null,
  string? PlanProblem = null,
  bool? HasLeftOutNeighbors = null,
  RegionLookOutput? Region = null);
