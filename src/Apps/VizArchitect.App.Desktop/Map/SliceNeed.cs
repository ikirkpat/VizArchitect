namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// What one sub-region asks for of the region it divides.
/// </summary>
/// <param name="Share">The part of the region's area the architect gave it, from 0 to 1; null to take only what it needs.</param>
/// <param name="Area">The least area its name and contents need.</param>
public sealed record SliceNeed(double? Share, double Area);
