using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A pair a link can go through: the pattern and the target point it ends at.
/// </summary>
/// <param name="PatternId">The pattern's ID.</param>
/// <param name="PatternName">The pattern's name, the link's label.</param>
/// <param name="TargetPointId">The target point's ID.</param>
/// <param name="TargetPointName">The target point's name.</param>
/// <param name="TargetPointIcon">The icon shown for the target point.</param>
public readonly record struct LinkPairDto(
  ItemId PatternId,
  string PatternName,
  ItemId TargetPointId,
  string TargetPointName,
  IntegrationIcon TargetPointIcon);
