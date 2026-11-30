using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// What the map remembers about one level while the system is open: where its boxes are, and how
/// far it's zoomed and panned. Never saved.
/// </summary>
public sealed class LevelScreenState
{
  /// <summary>
  /// Creates a level's screen state whose closed boxes are the size <paramref name="closedSizeOf"/>
  /// gives, or the usual size when it's null.
  /// </summary>
  /// <param name="closedSizeOf">How big a box is when closed: big enough for its text.</param>
  public LevelScreenState(Func<MapBoxViewModel, Size>? closedSizeOf = null)
  {
    Placements = new BoxPlacements(closedSizeOf);
  }

  /// <summary>
  /// Where each of the level's boxes sits.
  /// </summary>
  public BoxPlacements Placements { get; }

  /// <summary>
  /// How far the level is zoomed and panned.
  /// </summary>
  public MapViewport Viewport { get; } = new MapViewport();
}
