using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A link the user made from a source integration point on one build unit to a target
/// integration point on another, following a pattern that pairs the two points. It has no ID or
/// name of its own: it's known by its two ends, two points and pattern.
/// </summary>
/// <param name="Source">The build unit the link starts at.</param>
/// <param name="SourcePointId">The source integration point it starts from.</param>
/// <param name="Target">The build unit the link ends at.</param>
/// <param name="TargetPointId">The target integration point it ends at.</param>
/// <param name="PatternId">The pattern it follows.</param>
public sealed record Integration(
  BuildUnitRef Source,
  ItemId SourcePointId,
  BuildUnitRef Target,
  ItemId TargetPointId,
  ItemId PatternId);
