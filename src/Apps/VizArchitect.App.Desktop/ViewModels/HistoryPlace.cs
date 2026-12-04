namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One place in the Back and Forward history: a level the architect went to, and how they left
/// it on that visit.
/// </summary>
/// <param name="Level">The level shown.</param>
/// <param name="Name">The place's name in the list of past places: its last breadcrumb.</param>
/// <param name="SelectedKey">The key of the box selected when the architect left; null when none was.</param>
/// <param name="View">How far the level was zoomed and panned when the architect left; null before they leave it.</param>
public sealed record HistoryPlace(MapLevelViewModel Level, string Name, string? SelectedKey, MapViewSpot? View);
