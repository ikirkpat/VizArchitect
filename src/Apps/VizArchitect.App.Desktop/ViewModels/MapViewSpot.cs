namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// How far one map level was zoomed and panned, as plain numbers, so a view model can keep it and
/// ask the map to put it back.
/// </summary>
/// <param name="Zoom">How far it's zoomed: 1 is actual size.</param>
/// <param name="PanX">How far the map is moved across, in screen pixels.</param>
/// <param name="PanY">How far the map is moved down, in screen pixels.</param>
public sealed record MapViewSpot(double Zoom, double PanX, double PanY);
