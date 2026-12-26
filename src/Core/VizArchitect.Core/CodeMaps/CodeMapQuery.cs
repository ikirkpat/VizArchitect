using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// What one code level asks to see.
/// </summary>
/// <param name="Scope">What the level shows the inside of.</param>
/// <param name="Expanded">The boxes expanded in place on the level.</param>
/// <param name="ShowsPlatformLibraries">Whether the platform's own libraries are shown.</param>
/// <param name="Grouping">How the code is grouped: by namespace or by folder.</param>
/// <param name="ShowsExternalPackages">Whether external packages, platform libraries included, are shown.</param>
/// <param name="Collapsed">
/// The boxes the user collapsed that start open: the context boxes around nodes from outside the
/// scope (their component, build unit, namespaces or folders).
/// </param>
/// <param name="ShowsOtherBuildUnits">
/// Whether, below a build unit or a node in one, other build units and the links to and from them
/// are shown. The component level always shows them.
/// </param>
/// <param name="ShowsRegions">Whether the level shows its regions, with the nodes placed in them inside.</param>
public sealed record CodeMapQuery(
  CodeScope Scope,
  IReadOnlyCollection<CodeBoxKey> Expanded,
  bool ShowsPlatformLibraries,
  CodeGrouping Grouping,
  bool ShowsExternalPackages = true,
  bool ShowsOtherBuildUnits = true,
  IReadOnlyCollection<CodeBoxKey>? Collapsed = null,
  bool ShowsRegions = false);
