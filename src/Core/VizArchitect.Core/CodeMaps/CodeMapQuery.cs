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
public sealed record CodeMapQuery(
  CodeScope Scope,
  IReadOnlyCollection<CodeBoxKey> Expanded,
  bool ShowsPlatformLibraries,
  CodeGrouping Grouping,
  bool ShowsExternalPackages = true);
