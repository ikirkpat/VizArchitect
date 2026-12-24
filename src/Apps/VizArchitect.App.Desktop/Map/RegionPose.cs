using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where a region is and how it's turned, on the map or within the region around it.
/// </summary>
/// <param name="Center">Its center, in map units.</param>
/// <param name="Rotation">How far it's turned, in degrees, clockwise.</param>
public readonly record struct RegionPose(Point Center, double Rotation);
