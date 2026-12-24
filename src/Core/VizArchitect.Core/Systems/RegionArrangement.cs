namespace VizArchitect.Core.Systems;

/// <summary>
/// How a region was arranged by hand on one map level. Anything left out is automatic: placed by the
/// map's layout, not turned, or fitted to what it holds.
/// </summary>
/// <param name="Level">The map level.</param>
public sealed record RegionArrangement(MapLevelKey Level)
{
  /// <summary>Its center, measured from the center of the region it's nested in, if any.</summary>
  public RegionSpot? Center { get; init; }

  /// <summary>How far it's turned clockwise, in degrees, from the region it's nested in, if any.</summary>
  public double? Rotation { get; init; }

  /// <summary>Its size.</summary>
  public RegionSize? Size { get; init; }

  /// <summary>
  /// The size of its hollow middle, which is also the size of the region it surrounds; null for a
  /// solid region.
  /// </summary>
  public RegionSize? MiddleSize { get; init; }

  /// <summary>Where a sub-region goes in the order of its parent's, lowest first; null for any other region.</summary>
  public double? Place { get; init; }

  /// <summary>The part of its parent a sub-region takes up, from 0 to 1; null for any other region.</summary>
  public double? Share { get; init; }
}
