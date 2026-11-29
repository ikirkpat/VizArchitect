namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Who owns a box's item, which decides its fill.
/// </summary>
public enum BoxOwnership
{
  /// <summary>The open system: on a code level, the build unit viewed. Very light blue.</summary>
  Owned,

  /// <summary>Another build unit of the open system, shown on a code level. A darker light blue.</summary>
  OtherOwned,

  /// <summary>Outside the open system: an external system or an external package. Gray.</summary>
  External,
}
