using VizArchitect.Core.CodeMaps;

namespace VizArchitect.Core.Flows;

/// <summary>
/// What a method flow request asks for, in Core's terms.
/// </summary>
/// <param name="Member">The member scoped into.</param>
/// <param name="Collapsed">The paths of the nodes the screen has collapsed; their children are left out.</param>
/// <param name="Opened">The paths of the used members the screen has opened; any other used member below the top starts with its own flow closed.</param>
/// <param name="OpensUsedMembers">Whether every used member's own flow is open, whatever <paramref name="Opened"/> says.</param>
/// <param name="ShowsPlatformLibraries">Whether uses of the platform's own libraries are shown.</param>
public sealed record MethodFlowQuery(
  CodeBoxKey Member,
  IReadOnlyCollection<string> Collapsed,
  IReadOnlyCollection<string> Opened,
  bool OpensUsedMembers,
  bool ShowsPlatformLibraries);
