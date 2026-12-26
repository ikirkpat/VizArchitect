namespace VizArchitect.Core.Systems;

/// <summary>
/// What putting items in a region takes away.
/// </summary>
/// <param name="Placements">The nodes inside the items that leave their own regions.</param>
/// <param name="Connections">The connections it breaks, between regions that end up one inside the other.</param>
public sealed record RegionMoveDrops(
  IReadOnlyList<DroppedPlacement> Placements,
  IReadOnlyList<Integration> Connections);
