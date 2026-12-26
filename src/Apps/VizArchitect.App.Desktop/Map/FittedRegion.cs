using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A region that's been given its outline, with a spot for everything in it. Spots are measured from its
/// own center, before it's turned.
/// </summary>
/// <param name="Region">The region.</param>
/// <param name="Offset">Its center, measured from the region it divides; (0, 0) unless that's a solid rectangle.</param>
/// <param name="Outline">Its outline around (0, 0), not turned.</param>
/// <param name="Items">What's directly in it, its name first, with their spots.</param>
/// <param name="Divisions">Its sub-regions.</param>
/// <param name="Middle">The region it surrounds; null when there's none.</param>
/// <param name="Needs">What its sub-regions asked for; null when it isn't divided.</param>
public sealed record FittedRegion(
  RegionToPlace Region,
  Point Offset,
  RegionOutline Outline,
  IReadOnlyList<PlacedItem> Items,
  IReadOnlyList<FittedRegion> Divisions,
  FittedRegion? Middle,
  DivisionNeeds? Needs = null);
