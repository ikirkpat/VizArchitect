using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// How a region's box is drawn on a map level.
/// </summary>
/// <param name="Shape">Its shape; null for a sub-region, which is shaped by its parent.</param>
/// <param name="IsHollow">Whether it has an empty middle.</param>
/// <param name="Color">The color picked for it.</param>
/// <param name="Arrangement">How it's arranged on the level.</param>
/// <param name="SubRegionOrder">A sub-region's place among its parent's, from 1; null for any other region.</param>
/// <param name="MiddleRegionId">The region it surrounds; null for none.</param>
public sealed record RegionLookDto(
  RegionShape? Shape,
  bool IsHollow,
  RegionColor Color,
  RegionArrangementDto Arrangement,
  int? SubRegionOrder,
  ItemId? MiddleRegionId);
