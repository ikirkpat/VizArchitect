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

  /// <summary>A namespace found in a build unit's or external package's code.</summary>
  Namespace,

  /// <summary>A folder of a build unit's code on disk.</summary>
  CodeFolder,

  /// <summary>A file of a build unit's code.</summary>
  CodeFile,

  /// <summary>Code a build unit uses that the open system doesn't own.</summary>
  ExternalPackage,

  /// <summary>One step of a member's method flow.</summary>
  FlowStep,

  /// <summary>A named group of external packages, shown as one box on the map.</summary>
  PackageGroup,

  /// <summary>One external package's place in a package group, by package name.</summary>
  PackageGroupMember,
}
