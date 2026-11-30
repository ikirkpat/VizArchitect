namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Which way View → Layout lays boxes out: the way the groups of boxes run, and where the boxes in
/// the scope looked at go. Screen state: never saved.
/// </summary>
public enum LayoutOrientation
{
  /// <summary>Groups of boxes go down the map, each in rows, and the boxes in the scope go above the rest.</summary>
  TopToBottom,

  /// <summary>Groups of boxes go across the map, each in columns, and the boxes in the scope go left of the rest.</summary>
  LeftToRight,
}
