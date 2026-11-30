using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// One line on a code level: either every link of one pattern between two shown boxes that are
/// the links' own nodes, or every link of any pattern between two shown boxes that it was rolled
/// up to because an end is inside a closed box.
/// </summary>
/// <param name="From">The box the links start in.</param>
/// <param name="To">The box they end in; the same as <paramref name="From"/> for a self call.</param>
/// <param name="PatternId">The pattern they follow, or null for a rolled-up line, which mixes them.</param>
/// <param name="Count">How many links it stands for.</param>
/// <param name="Mismatch">Set when the far end isn't in the other build unit's code now.</param>
/// <param name="Breakdown">How many of its links follow each pattern, in the order first seen.</param>
public sealed record CodeMapLine(
  CodeBoxKey From,
  CodeBoxKey To,
  ItemId? PatternId,
  int Count,
  CodeMismatch? Mismatch,
  IReadOnlyList<CodePatternCount> Breakdown);
