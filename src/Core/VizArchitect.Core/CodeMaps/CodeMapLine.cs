using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// One line on a code level: either every link of one pattern between two shown boxes that are
/// the links' own nodes, or every link rolled up to two shown boxes because an end is inside a
/// closed box, under the pattern their patterns roll up into for those boxes.
/// </summary>
/// <param name="From">The box the links start in.</param>
/// <param name="To">The box they end in; the same as <paramref name="From"/> for a self call.</param>
/// <param name="PatternId">
/// The pattern the line shows: the links' own pattern, the pattern they roll up into, or null for a
/// plain rolled-up line when no pattern along their roll-up chains can join the two boxes.
/// </param>
/// <param name="IsRollUp">Whether its links were rolled up from inside closed boxes.</param>
/// <param name="Count">How many links it stands for.</param>
/// <param name="Mismatch">Set when the far end isn't in the other build unit's code now.</param>
/// <param name="Breakdown">How many of its links follow each pattern, in the order first seen.</param>
/// <param name="SavedLink">
/// The saved link between two build units the line also shows, if any; rolled-up links of its
/// pattern between the same boxes share its line.
/// </param>
/// <param name="IsMissingReference">
/// Set on a rolled-up line between two build units when no saved link of its pattern joins them:
/// the code uses a build unit nothing says it references.
/// </param>
/// <param name="PlanStatus">
/// Its statuses under the open plan, combined from the links it's made of; null with no plan open.
/// </param>
/// <param name="IsWhollyRemoved">
/// Whether the open plan removes every link it stands for, and its saved link if it has one.
/// <paramref name="PlanStatus"/> says removed as soon as every changed link is removed.
/// </param>
public sealed record CodeMapLine(
  CodeBoxKey From,
  CodeBoxKey To,
  ItemId? PatternId,
  bool IsRollUp,
  int Count,
  CodeMismatch? Mismatch,
  IReadOnlyList<CodePatternCount> Breakdown,
  Integration? SavedLink = null,
  bool IsMissingReference = false,
  PlanStatusSet? PlanStatus = null,
  bool IsWhollyRemoved = false);
