using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// What one code level of the map asks to see.
/// </summary>
/// <param name="Scope">What the level shows the inside of.</param>
/// <param name="Expanded">The boxes expanded in place on the level.</param>
/// <param name="ShowsPlatformLibraries">Whether the platform's own libraries are shown.</param>
/// <param name="ShowsExternalPackages">Whether external packages, platform libraries included, are shown.</param>
/// <param name="Collapsed">
/// The boxes the user collapsed, so the ones that start open (the context boxes around nodes from
/// outside the scope) stay closed; empty when not given.
/// </param>
/// <param name="ShowsOtherBuildUnits">
/// Whether, below a build unit or a node in one, other build units and the links to and from them
/// are shown. The component level always shows them.
/// </param>
/// <param name="DiffsOnly">
/// Whether to leave out the boxes outside the open plan's diffs, and every line to them. Needs an
/// open plan.
/// </param>
/// <param name="Grouping">
/// How build units' code is grouped on the level: the window's choice, or the system's starting
/// grouping. Packages are always grouped by namespace.
/// </param>
/// <param name="OpenDiffs">
/// When set, also opens the open plan's diff boxes (see <see cref="DiffOpeningRequest"/>), and
/// the answer names them in <see cref="CodeMapDto.OpenedDiffs"/>, and the boxes on the call stack
/// from its starting boxes in <see cref="CodeMapDto.CallStack"/>. Needs an open plan.
/// </param>
/// <param name="ShowsRegions">Whether the level shows its regions, with the nodes placed in them inside.</param>
public sealed record CodeMapRequest(
  CodeScopeRef Scope,
  IReadOnlyCollection<CodeBoxRef> Expanded,
  bool ShowsPlatformLibraries,
  bool ShowsExternalPackages = true,
  bool ShowsOtherBuildUnits = true,
  IReadOnlyCollection<CodeBoxRef>? Collapsed = null,
  bool DiffsOnly = false,
  CodeGrouping Grouping = CodeGrouping.Namespace,
  DiffOpeningRequest? OpenDiffs = null,
  bool ShowsRegions = false);
