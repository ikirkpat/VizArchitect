namespace VizArchitect.Domain.Common;

/// <summary>
/// How far a box on a level is from the scope looked at, through the system's tree, nearest first.
/// The map lays boxes out in this order.
/// </summary>
public enum ScopeDistance
{
  /// <summary>In the scope: what the level shows the inside of.</summary>
  InScope,

  /// <summary>Elsewhere in the scope's own build unit (or package).</summary>
  ElsewhereInBuildUnit,

  /// <summary>Another build unit of the scope's component.</summary>
  OtherBuildUnit,

  /// <summary>A build unit of another component.</summary>
  OtherComponent,

  /// <summary>Outside the system: an external package, or an external system.</summary>
  OutsideSystem,
}
