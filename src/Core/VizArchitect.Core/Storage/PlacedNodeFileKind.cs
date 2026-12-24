namespace VizArchitect.Core.Storage;

/// <summary>
/// What kind of node a region's file places in it.
/// </summary>
public enum PlacedNodeFileKind
{
  /// <summary>A component.</summary>
  Component,

  /// <summary>A build unit.</summary>
  BuildUnit,

  /// <summary>An external system.</summary>
  ExternalSystem,

  /// <summary>Every version of an external package.</summary>
  Package,

  /// <summary>A package group.</summary>
  PackageGroup,

  /// <summary>A code item in a build unit or an external package.</summary>
  Code,
}
