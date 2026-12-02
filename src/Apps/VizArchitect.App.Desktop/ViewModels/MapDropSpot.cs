namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Where on the map something was dropped from the palette, in map coordinates.
/// </summary>
/// <param name="X">How far right.</param>
/// <param name="Y">How far down.</param>
public sealed record MapDropSpot(double X, double Y);
