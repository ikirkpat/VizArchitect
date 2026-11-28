using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Names one link: its two ends, the points it joins, and the pattern it follows. Used to add or
/// remove a link.
/// </summary>
/// <param name="Source">The item the link starts at.</param>
/// <param name="SourcePointId">The source integration point it starts from.</param>
/// <param name="Target">The item the link ends at.</param>
/// <param name="TargetPointId">The target integration point it ends at.</param>
/// <param name="PatternId">The pattern it follows.</param>
public readonly record struct IntegrationRef(
  LinkEndRef Source,
  ItemId SourcePointId,
  LinkEndRef Target,
  ItemId TargetPointId,
  ItemId PatternId);
