namespace VizArchitect.Domain.Common;

/// <summary>
/// The kind of item on the map.
/// </summary>
public enum ItemKind
{
  /// <summary>A component of the system.</summary>
  Component,

  /// <summary>A build unit of a component.</summary>
  BuildUnit,

  /// <summary>The open system.</summary>
  System,

  /// <summary>A system the open system talks to.</summary>
  ExternalSystem,

  /// <summary>A type found in a build unit's or external package's code.</summary>
  Type,

  /// <summary>A member of a type found in code.</summary>
  Member,
}
