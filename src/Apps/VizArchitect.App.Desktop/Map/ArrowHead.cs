using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The two back corners of an arrowhead; its tip is the line's end.
/// </summary>
/// <param name="Left">The corner to the left of the line, looking from start to end.</param>
/// <param name="Right">The corner to the right of the line.</param>
public readonly record struct ArrowHead(Point Left, Point Right);
