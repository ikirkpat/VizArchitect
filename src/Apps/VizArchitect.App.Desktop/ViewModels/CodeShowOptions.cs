using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// What the map levels show, as the View menu sets it. Screen state: never saved.
/// </summary>
/// <param name="ShowsPlatformLibraries">Whether the platform's own libraries are shown.</param>
/// <param name="ShowsExternalPackages">Whether external packages, platform libraries included, are shown.</param>
/// <param name="ShowsOtherBuildUnits">Whether a build unit's code levels show other build units and the links to and from them.</param>
/// <param name="Grouping">How build units' code is grouped: by namespace or by folder, the window's own choice.</param>
/// <param name="ShowsRegions">Whether levels show their regions, with the nodes placed in them inside.</param>
public sealed record CodeShowOptions(
  bool ShowsPlatformLibraries,
  bool ShowsExternalPackages,
  bool ShowsOtherBuildUnits,
  CodeGrouping Grouping = CodeGrouping.Namespace,
  bool ShowsRegions = true)
{
  /// <summary>
  /// What the View menu starts with: external packages, other build units and regions shown,
  /// platform libraries hidden.
  /// </summary>
  public static CodeShowOptions Default { get; } = new CodeShowOptions(false, true, true);
}
