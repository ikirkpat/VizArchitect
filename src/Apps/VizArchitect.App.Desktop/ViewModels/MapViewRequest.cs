namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A change to how a map level is shown that only the map itself can make, because boxes'
/// positions and the zoom and pan are screen state.
/// </summary>
public enum MapViewRequest
{
  /// <summary>Zoom and pan so every box is in view.</summary>
  FitToView,

  /// <summary>Lay every box out again, then fit them all in view.</summary>
  ResetLayout,

  /// <summary>Pan so the selected boxes and lines are in the middle of the view.</summary>
  CenterOnSelectedBox,

  /// <summary>Zoom and pan back to the level's <see cref="MapLevelViewModel.PendingView"/>.</summary>
  RestoreView,
}
