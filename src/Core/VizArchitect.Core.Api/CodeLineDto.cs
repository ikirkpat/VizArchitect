using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One line on a code level: every link of one pattern between two shown boxes that are the links'
/// own nodes, or, rolled up, every link of any pattern between two boxes holding their ends.
/// </summary>
/// <param name="From">The box the links start in.</param>
/// <param name="To">The box they end in; the same as <paramref name="From"/> for a self call.</param>
/// <param name="PatternName">Their pattern's name, shown as the line's label; null for a rolled-up line, which has no label.</param>
/// <param name="Count">How many links it stands for.</param>
/// <param name="Mismatch">Set when a far end isn't in the other build unit's code now.</param>
/// <param name="ArrowHead">How the arrowhead at its end is drawn, as its pattern says; open for a rolled-up line.</param>
/// <param name="Breakdown">How many of its links follow each pattern, in the order first seen; empty when not given.</param>
public sealed record CodeLineDto(
  CodeBoxRef From,
  CodeBoxRef To,
  string? PatternName,
  int Count,
  MismatchDto? Mismatch,
  ArrowHeadStyle ArrowHead = ArrowHeadStyle.Open,
  IReadOnlyList<PatternCountDto>? Breakdown = null);
