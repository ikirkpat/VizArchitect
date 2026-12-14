using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Asks for one member's method flow.
/// </summary>
/// <param name="Member">The member scoped into: a method, a property with code, or an operator.</param>
/// <param name="Collapsed">The paths (<see cref="FlowNodeDto.Path"/>) of the nodes the screen has collapsed; their children are left out.</param>
/// <param name="Opened">The paths of the used members the screen has opened. A used member below the top starts with its own flow closed.</param>
/// <param name="OpensUsedMembers">Whether every used member's own flow is open, whatever <paramref name="Opened"/> says, to see the whole flow.</param>
/// <param name="ShowsPlatformLibraries">Whether uses of the platform's own libraries are shown.</param>
/// <param name="DiffsOnly">
/// Whether to leave out the nodes outside the open plan's diffs. Needs an open plan.
/// </param>
/// <param name="Grouping">
/// How build units' code is grouped in the flow's breadcrumbs: the window's choice, or the system's starting
/// grouping. Packages are always grouped by namespace.
/// </param>
public sealed record MethodFlowRequest(
  CodeBoxRef Member,
  IReadOnlyCollection<string> Collapsed,
  IReadOnlyCollection<string> Opened,
  bool OpensUsedMembers,
  bool ShowsPlatformLibraries,
  bool DiffsOnly = false,
  CodeGrouping Grouping = CodeGrouping.Namespace);
