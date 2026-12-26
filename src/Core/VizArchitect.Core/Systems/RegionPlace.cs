using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Where one region goes on a map level.
/// </summary>
/// <param name="RegionId">The region's ID.</param>
/// <param name="Arrangement">Its arrangement on its level, replacing the saved one.</param>
public sealed record RegionPlace(ItemId RegionId, RegionArrangement Arrangement);
