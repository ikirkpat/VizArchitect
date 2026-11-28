using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A link the user made from a source integration point on one item to a target integration point
/// on another, following a pattern that pairs the two points. It has no ID or
/// name of its own: it's known by its two ends, two points and pattern.
/// </summary>
/// <param name="Source">The item the link starts at.</param>
/// <param name="SourcePointId">The source integration point it starts from.</param>
/// <param name="Target">The item the link ends at.</param>
/// <param name="TargetPointId">The target integration point it ends at.</param>
/// <param name="PatternId">The pattern it follows.</param>
public sealed record Integration(
  LinkEnd Source,
  ItemId SourcePointId,
  LinkEnd Target,
  ItemId TargetPointId,
  ItemId PatternId);
