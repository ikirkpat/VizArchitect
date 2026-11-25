using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A line the map drew, and where.
/// </summary>
/// <param name="Line">The line.</param>
/// <param name="Ends">Where it starts and ends, in map units.</param>
/// <param name="LabelSpot">Where its label goes, in map units.</param>
public readonly record struct DrawnLine(MapLineViewModel Line, LineEnds Ends, Point LabelSpot);
