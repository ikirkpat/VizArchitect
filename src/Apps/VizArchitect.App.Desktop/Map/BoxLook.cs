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

  /// <summary>It's another copy of what the selected box stands for, on a method flow.</summary>
  Highlighted,

  /// <summary>The link being drawn can end at it.</summary>
  Target,

  /// <summary>The link being drawn can't end at it.</summary>
  NotAllowed,

  /// <summary>The code item being dragged moves into it when it's dropped here.</summary>
  DropTarget,
}
