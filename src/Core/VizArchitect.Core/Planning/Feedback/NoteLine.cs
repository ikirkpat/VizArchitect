using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// A line a comment is on: the line drawn between two boxes under one pattern, rolled up or not.
/// A comment on it is on that line only, not on the links it stands for.
/// </summary>
/// <param name="From">The box the line starts at.</param>
/// <param name="To">The box the line ends at.</param>
/// <param name="PatternId">The line's pattern; null for a plain rolled-up line with no pattern.</param>
public sealed record NoteLine(PlanItemRef From, PlanItemRef To, ItemId? PatternId);
