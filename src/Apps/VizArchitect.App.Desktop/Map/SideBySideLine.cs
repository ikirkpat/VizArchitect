using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// One of several lines between the same two boxes, drawn side by side, in map units.
/// </summary>
/// <param name="Ends">Where the line starts and ends, moved sideways from the other lines.</param>
/// <param name="LabelSpot">Where its label goes, apart from the other lines' labels.</param>
public readonly record struct SideBySideLine(LineEnds Ends, Point LabelSpot);
