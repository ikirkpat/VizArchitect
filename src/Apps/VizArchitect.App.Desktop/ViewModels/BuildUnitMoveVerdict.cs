namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// What dropping dragged build units on a component would do, as far as the map knows yet.
/// </summary>
public enum BuildUnitMoveVerdict
{
  /// <summary>Core's answer hasn't come back yet; the drop still checks.</summary>
  Unknown,

  /// <summary>The build units would move into the component.</summary>
  Allowed,

  /// <summary>Core would refuse the move, such as for a name already taken there.</summary>
  Refused,
}
