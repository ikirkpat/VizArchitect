namespace VizArchitect.Core.Api;

/// <summary>
/// What one code level of the map asks to see.
/// </summary>
/// <param name="Scope">What the level shows the inside of.</param>
/// <param name="Expanded">The boxes expanded in place on the level.</param>
/// <param name="ShowsPlatformLibraries">Whether the platform's own libraries are shown.</param>
/// <param name="ShowsExternalPackages">Whether external packages, platform libraries included, are shown.</param>
/// <param name="ShowsOtherBuildUnits">
/// Whether, below a build unit or a node in one, other build units and the links to and from them
/// are shown. The component level always shows them.
/// </param>
public sealed record CodeMapRequest(
  CodeScopeRef Scope,
  IReadOnlyCollection<CodeBoxRef> Expanded,
  bool ShowsPlatformLibraries,
  bool ShowsExternalPackages = true,
  bool ShowsOtherBuildUnits = true);
