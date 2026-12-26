namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// What a palette entry adds when it's dropped on the map.
/// </summary>
public enum PaletteItemKind
{
  /// <summary>An external system, on the world level.</summary>
  ExternalSystem,

  /// <summary>A component, on the system level.</summary>
  Component,

  /// <summary>A build unit, on a component's level.</summary>
  BuildUnit,

  /// <summary>An external package, on a component's level.</summary>
  ExternalPackage,

  /// <summary>A region, on any level that holds regions.</summary>
  Region,

  /// <summary>A code item of a build unit or package, on a code level.</summary>
  Code,

  /// <summary>A step that uses a member, on a method flow level.</summary>
  MemberUse,

  /// <summary>A decision, on a method flow level.</summary>
  Decision,

  /// <summary>A loop, on a method flow level.</summary>
  Loop,

  /// <summary>A try block, on a method flow level.</summary>
  TryBlock,

  /// <summary>An exit, such as a return, on a method flow level.</summary>
  Exit,
}
