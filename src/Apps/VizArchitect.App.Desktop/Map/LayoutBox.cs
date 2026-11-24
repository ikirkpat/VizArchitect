using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A box to place on the map: its key and its size.
/// </summary>
public sealed record LayoutBox(string Key, Size Size);
