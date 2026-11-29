using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// One line on a code level: every link of one pattern between two shown boxes, rolled up.
/// </summary>
/// <param name="From">The box the links start in.</param>
/// <param name="To">The box they end in; the same as <paramref name="From"/> for a self call.</param>
/// <param name="PatternId">The pattern they follow.</param>
/// <param name="Count">How many links it stands for.</param>
/// <param name="Mismatch">Set when the far end isn't in the other build unit's code now.</param>
public sealed record CodeMapLine(CodeBoxKey From, CodeBoxKey To, ItemId PatternId, int Count, CodeMismatch? Mismatch);
