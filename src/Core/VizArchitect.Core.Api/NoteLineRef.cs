using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A line a comment is on: the line drawn between two boxes under one pattern, rolled up or not.
/// </summary>
/// <param name="From">The box the line starts at.</param>
/// <param name="To">The box the line ends at.</param>
/// <param name="PatternId">The line's pattern; null for a plain rolled-up line with no pattern.</param>
public readonly record struct NoteLineRef(PlanItemRef From, PlanItemRef To, ItemId? PatternId);
