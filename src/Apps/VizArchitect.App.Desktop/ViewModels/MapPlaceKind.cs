namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The sort of level a <see cref="MapPlace"/> names.
/// </summary>
public enum MapPlaceKind
{
  /// <summary>The world level.</summary>
  World,

  /// <summary>The system level.</summary>
  System,

  /// <summary>A component's level.</summary>
  Component,

  /// <summary>A code level.</summary>
  Code,

  /// <summary>An opened region.</summary>
  Region,

  /// <summary>A member's method flow.</summary>
  Flow,
}
