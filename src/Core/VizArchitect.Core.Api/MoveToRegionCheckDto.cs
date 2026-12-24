namespace VizArchitect.Core.Api;

/// <summary>
/// What putting items in a region, or a region in another's middle, would do. Reading it changes
/// nothing.
/// </summary>
/// <param name="RefusedReason">Why it's refused; null when it isn't.</param>
/// <param name="PlacementsDropped">The nodes inside the items that would leave their own regions.</param>
/// <param name="ConnectionsDropped">The region connections it would remove.</param>
public sealed record MoveToRegionCheckDto(
  string? RefusedReason,
  IReadOnlyList<PlacementDto> PlacementsDropped,
  IReadOnlyList<IntegrationDto> ConnectionsDropped);
