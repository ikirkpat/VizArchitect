namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// How a line is drawn.
/// </summary>
public enum LineLook
{
  /// <summary>As usual.</summary>
  Normal,

  /// <summary>It's the selected line.</summary>
  Selected,

  /// <summary>It goes to or from the selected box, or a box inside it.</summary>
  Connected,
}
