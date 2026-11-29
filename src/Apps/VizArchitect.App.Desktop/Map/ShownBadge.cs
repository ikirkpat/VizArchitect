using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A badge drawn on a build unit's box, and where, in map units.
/// </summary>
/// <param name="Text">What it says, such as "code not found" or "new".</param>
/// <param name="Spot">Where it's drawn.</param>
/// <param name="Tooltip">What its tooltip says, or null for none.</param>
public sealed record ShownBadge(string Text, Rect Spot, string? Tooltip);
