using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One line on a code level: every link of one pattern between two shown boxes that are the links'
/// own nodes, or, rolled up, every link between two boxes holding their ends, under the pattern
/// their patterns roll up into for those boxes.
/// </summary>
/// <param name="From">The box the links start in.</param>
/// <param name="To">The box they end in; the same as <paramref name="From"/> for a self call.</param>
/// <param name="PatternName">The line's pattern's name, shown as its label; null only for a plain rolled-up line, which no pattern can join.</param>
/// <param name="Count">How many links it stands for.</param>
/// <param name="Mismatch">Set when a far end isn't in the other build unit's code now.</param>
/// <param name="ArrowHead">How the arrowhead at its end is drawn, as its pattern says; open for a plain rolled-up line.</param>
/// <param name="Breakdown">How many of its links follow each pattern, in the order first seen; empty when not given.</param>
/// <param name="IsRollUp">Whether its links were rolled up from inside closed boxes, so Show Breakdown applies.</param>
/// <param name="Link">The saved link between two build units the line also shows, if any; it can be removed.</param>
/// <param name="LinkPoints">The names of the points <paramref name="Link"/> joins; null when there's no saved link.</param>
/// <param name="IsMissingReference">
/// Set on a rolled-up line between two build units that no saved link of its pattern joins: the
/// code uses a build unit nothing says it references.
/// </param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
/// <param name="IsWhollyRemoved">
/// Whether the open plan removes every link it stands for. <paramref name="PlanStatus"/> says removed
/// as soon as every changed link is removed, even with unchanged links in it.
/// </param>
public sealed record CodeLineDto(
  CodeBoxRef From,
  CodeBoxRef To,
  string? PatternName,
  int Count,
  MismatchDto? Mismatch,
  ArrowHeadStyle ArrowHead = ArrowHeadStyle.Open,
  IReadOnlyList<PatternCountDto>? Breakdown = null,
  bool IsRollUp = false,
  IntegrationRef? Link = null,
  bool IsMissingReference = false,
  LinkPointNamesDto? LinkPoints = null,
  PlanStatusDto? PlanStatus = null,
  bool IsWhollyRemoved = false);
