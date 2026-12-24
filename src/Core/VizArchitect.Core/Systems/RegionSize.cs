namespace VizArchitect.Core.Systems;

/// <summary>
/// How big a region, or its hollow middle, is before it's turned.
/// </summary>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
public readonly record struct RegionSize(double Width, double Height);
