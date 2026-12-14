namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A window just opened, and the window it was opened from, whose boxes' spots it starts with.
/// </summary>
/// <param name="Window">The window opened.</param>
/// <param name="From">The window it was opened from.</param>
public sealed record WindowOpenedEventArgs(MainWindowViewModel Window, MainWindowViewModel From);
