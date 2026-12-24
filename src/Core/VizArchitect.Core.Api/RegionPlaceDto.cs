using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Where to put one region on a map level.
/// </summary>
/// <param name="RegionId">The region's ID.</param>
/// <param name="Arrangement">Its arrangement there, replacing the saved one.</param>
public sealed record RegionPlaceDto(ItemId RegionId, RegionArrangementDto Arrangement);
