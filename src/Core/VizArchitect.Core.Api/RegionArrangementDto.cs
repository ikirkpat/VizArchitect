namespace VizArchitect.Core.Api;

/// <summary>
/// How a region is arranged by hand on one map level. A null field is automatic: placed by the map's
/// layout, not turned, or fitted to what the region holds.
/// </summary>
/// <param name="X">How far right its center is, from the center of the region it's nested in, if any.</param>
/// <param name="Y">How far down its center is, measured the same way.</param>
/// <param name="Rotation">How far it's turned clockwise, in degrees, from the region it's nested in, if any.</param>
/// <param name="Width">Its width before it's turned.</param>
/// <param name="Height">Its height before it's turned.</param>
/// <param name="MiddleWidth">The width of its hollow middle; null for a solid region.</param>
/// <param name="MiddleHeight">The height of its hollow middle; null for a solid region.</param>
/// <param name="Share">The part of its parent a sub-region takes up, from 0 to 1; null for any other region.</param>
public sealed record RegionArrangementDto(
  double? X = null,
  double? Y = null,
  double? Rotation = null,
  double? Width = null,
  double? Height = null,
  double? MiddleWidth = null,
  double? MiddleHeight = null,
  double? Share = null);
