using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Names one link: its two build units, the points it joins, and the pattern it follows. Used to
/// add or remove a link.
/// </summary>
/// <param name="SourceComponentId">The component of the build unit the link starts at.</param>
/// <param name="SourceBuildUnitId">The build unit the link starts at.</param>
/// <param name="SourcePointId">The source integration point it starts from.</param>
/// <param name="TargetComponentId">The component of the build unit the link ends at.</param>
/// <param name="TargetBuildUnitId">The build unit the link ends at.</param>
/// <param name="TargetPointId">The target integration point it ends at.</param>
/// <param name="PatternId">The pattern it follows.</param>
public readonly record struct IntegrationRef(
  ItemId SourceComponentId,
  ItemId SourceBuildUnitId,
  ItemId SourcePointId,
  ItemId TargetComponentId,
  ItemId TargetBuildUnitId,
  ItemId TargetPointId,
  ItemId PatternId);
