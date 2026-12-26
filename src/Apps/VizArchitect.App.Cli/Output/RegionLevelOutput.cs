namespace VizArchitect.App.Cli.Output;

/// <summary>
/// How a region is arranged by hand on one map level. A field left out is automatic.
/// </summary>
/// <param name="Level">The map level, written as a scope.</param>
/// <param name="X">How far right its center is, from the center of the region it's in, if any.</param>
/// <param name="Y">How far down its center is, measured the same way.</param>
/// <param name="Rotation">How far it's turned clockwise, in degrees.</param>
/// <param name="Width">Its width before it's turned.</param>
/// <param name="Height">Its height before it's turned.</param>
/// <param name="MiddleWidth">The width of its hollow middle.</param>
/// <param name="MiddleHeight">The height of its hollow middle.</param>
/// <param name="Order">A sub-region's place among its parent's, from 1.</param>
/// <param name="Share">The part of its parent a sub-region takes up, from 0 to 1.</param>
public sealed record RegionLevelOutput(
  string Level,
  double? X,
  double? Y,
  double? Rotation,
  double? Width,
  double? Height,
  double? MiddleWidth,
  double? MiddleHeight,
  int? Order,
  double? Share);
