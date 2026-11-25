namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// What the map remembers about one level while the system is open: where its boxes are, and how
/// far it's zoomed and panned. Never saved.
/// </summary>
public sealed class LevelScreenState
{
  /// <summary>
  /// Where each of the level's boxes sits.
  /// </summary>
  public BoxPlacements Placements { get; } = new BoxPlacements();

  /// <summary>
  /// How far the level is zoomed and panned.
  /// </summary>
  public MapViewport Viewport { get; } = new MapViewport();
}
