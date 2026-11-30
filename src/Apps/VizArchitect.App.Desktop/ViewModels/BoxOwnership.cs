namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Who owns a box's item, which decides its fill.
/// </summary>
public enum BoxOwnership
{
  /// <summary>The open system, in the scope looked at: on a code level, the nodes inside it. A slightly darker blue.</summary>
  Owned,

  /// <summary>Elsewhere in the open system, outside the scope looked at: another build unit, or a node elsewhere in the same one. Light blue.</summary>
  OtherOwned,

  /// <summary>Outside the open system: an external system or an external package. Gray.</summary>
  External,
}
