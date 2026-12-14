namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Where a place opens: in the tab shown, in a new tab, or in a new window.
/// </summary>
public enum OpenWay
{
  /// <summary>In the tab shown, as a plain open does.</summary>
  InPlace,

  /// <summary>In a new tab that stays behind the one shown until it's clicked.</summary>
  NewTabBehind,

  /// <summary>In a new tab that's shown at once.</summary>
  NewTabInFront,

  /// <summary>In a new window.</summary>
  NewWindow,
}
