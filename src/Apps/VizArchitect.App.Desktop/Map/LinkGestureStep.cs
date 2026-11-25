namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// What a pointer event means while linking.
/// </summary>
public enum LinkGestureStep
{
  /// <summary>Nothing to do yet.</summary>
  None,

  /// <summary>Finish linking where the pointer is.</summary>
  Activate,

  /// <summary>Pan the map by <see cref="LinkGestureResult.PanBy"/>.</summary>
  Pan,
}
