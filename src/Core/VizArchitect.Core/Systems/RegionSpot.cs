namespace VizArchitect.Core.Systems;

/// <summary>
/// Where a region's center is: on the map, or from the center of the region it's nested in.
/// </summary>
/// <param name="X">How far to the right.</param>
/// <param name="Y">How far down.</param>
public readonly record struct RegionSpot(double X, double Y);
