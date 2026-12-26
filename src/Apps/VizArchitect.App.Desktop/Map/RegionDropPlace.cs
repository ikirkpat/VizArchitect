namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// What part of a region dragged boxes would be dropped on.
/// </summary>
public enum RegionDropPlace
{
  /// <summary>In it.</summary>
  Inside,

  /// <summary>In its hollow middle.</summary>
  Middle,

  /// <summary>Another place among its sub-regions.</summary>
  Order,
}
