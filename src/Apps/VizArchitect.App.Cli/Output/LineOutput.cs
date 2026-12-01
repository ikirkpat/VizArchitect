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
public sealed record LineOutput(
  string From,
  string To,
  string? Pattern,
  int Count,
  bool IsRollUp,
  IReadOnlyList<BreakdownOutput> Breakdown,
  MismatchOutput? Mismatch,
  bool IsMissingReference);
