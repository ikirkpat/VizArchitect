using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where a line starts and ends, in map units.
/// </summary>
/// <param name="Start">Where it starts: on the source box's edge.</param>
/// <param name="End">Where it ends: on the target box's edge, at the arrow's tip.</param>
public readonly record struct LineEnds(Point Start, Point End);
