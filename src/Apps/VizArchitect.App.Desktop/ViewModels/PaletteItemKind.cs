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

  /// <summary>A code item of a build unit or package, on a code level.</summary>
  Code,
}
