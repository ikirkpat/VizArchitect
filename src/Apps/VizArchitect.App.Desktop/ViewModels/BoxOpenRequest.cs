namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A box to open, and the way to open it: in the tab shown, in a new tab, or in a new window.
/// </summary>
/// <param name="Box">The box opened.</param>
/// <param name="Way">Where its level opens.</param>
public sealed record BoxOpenRequest(MapBoxViewModel Box, OpenWay Way);
