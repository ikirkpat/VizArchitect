using Avalonia;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A source point's icon shown beside the hovered box, and where.
/// </summary>
/// <param name="Point">The source point.</param>
/// <param name="Spot">Where its icon is, in map units.</param>
public readonly record struct ShownIcon(SourcePointDto Point, Rect Spot);
