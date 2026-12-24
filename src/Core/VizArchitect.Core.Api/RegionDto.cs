using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A named, colored area drawn on the map, with nodes and other regions in it.
/// </summary>
/// <param name="Id">The region's ID.</param>
/// <param name="Name">The region's name.</param>
/// <param name="Description">An optional description.</param>
/// <param name="Shape">Its shape; null for a sub-region, which is shaped by its parent.</param>
/// <param name="IsHollow">Whether it has an empty middle, where it can surround another region.</param>
/// <param name="IsSubRegion">Whether it's a part its parent is divided into.</param>
/// <param name="Color">The color picked for it.</param>
/// <param name="ParentId">The region it's in, through any regions that surround it; null for none.</param>
/// <param name="SurroundedById">The region right around it; null for none.</param>
/// <param name="MiddleRegionId">The region it surrounds; null for none.</param>
/// <param name="Placements">The nodes placed in it, in the order they were placed.</param>
/// <param name="Levels">Its arrangement on each map level it was arranged on.</param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
public sealed record RegionDto(
  ItemId Id,
  string Name,
  string? Description,
  RegionShape? Shape,
  bool IsHollow,
  bool IsSubRegion,
  RegionColor Color,
  ItemId? ParentId,
  ItemId? SurroundedById,
  ItemId? MiddleRegionId,
  IReadOnlyList<PlacementDto> Placements,
  IReadOnlyList<RegionPlacementOnLevelDto> Levels,
  PlanStatusDto? PlanStatus = null);
