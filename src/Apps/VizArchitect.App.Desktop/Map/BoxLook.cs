namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// How a box is drawn.
/// </summary>
public enum BoxLook
{
  /// <summary>As usual.</summary>
  Normal,

  /// <summary>It's the selected box.</summary>
  Selected,

  /// <summary>The link being drawn can end at it.</summary>
  Target,

  /// <summary>The link being drawn can't end at it.</summary>
  NotAllowed,
}
